
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;
using ShamsTech.ViewModels;
using Microsoft.AspNetCore.Identity.UI.Services;
using ShamsTech.Services;

namespace ShamsTech.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly IEmailSender _emailSender;
    private readonly INotificationService _notifications;
    private readonly ILogger<AccountController> _logger;

    private static readonly string[] PublicRoles = { "Customer", "EnergyCompany", "Supplier" };
    private static readonly string[] AllowedLicenseExtensions = { ".pdf", ".jpg", ".jpeg", ".png" };
    private const long MaximumLicenseSize = 5 * 1024 * 1024;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IWebHostEnvironment environment,
        IEmailSender emailSender,
        INotificationService notifications,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _environment = environment;
        _emailSender = emailSender;
        _notifications = notifications;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(
            model.Email.Trim());

        if (user == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Email or password is incorrect.");

            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var roles = await _userManager.GetRolesAsync(user);

            var role = roles.FirstOrDefault(r =>
                r == "Admin" || PublicRoles.Contains(r));

            // Admin
            if (role == "Admin")
                return RedirectToAction("Dashboard", "Admin");

            // Company accounts
            if (role == "EnergyCompany" || role == "Supplier")
            {
                return RedirectToAction("Index", "CompanyAccess");
            }

            // Customer
            if (!string.IsNullOrWhiteSpace(returnUrl)
                && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToRoleHome(role ?? "");
        }

        if (result.IsNotAllowed)
        {
            ModelState.AddModelError(
                string.Empty,
                "Your email address has not been confirmed.");
        }
        else if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                "Your account is temporarily locked.");
        }
        else
        {
            ModelState.AddModelError(
                string.Empty,
                "Email or password is incorrect.");
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        TempData["AccountMessage"] = "You do not have permission to open that page.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!PublicRoles.Contains(model.Role))
        {
            ModelState.AddModelError(
                nameof(model.Role),
                "This account type cannot register here");
        }

        if (model.Role == "EnergyCompany" || model.Role == "Supplier")
        {
            ValidateLicenseFile(model.LicenseFile);

            if (!string.IsNullOrWhiteSpace(model.RegistrationNumber))
            {
                bool registrationExists = await _context.Companies
                    .AnyAsync(c =>
                        c.RegistrationNumber == model.RegistrationNumber.Trim());

                if (registrationExists)
                {
                    ModelState.AddModelError(
                        nameof(model.RegistrationNumber),
                        "This registration number is already used");
                }
            }
        }

        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim();

        if (await _userManager.FindByEmailAsync(email) != null)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "This email is already registered");

            return View(model);
        }

        string? savedLicensePath = null;

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                PhoneNumber = NormalizeJordanianPhoneNumber(model.PhoneNumber)
            };

            var createUserResult =
                await _userManager.CreateAsync(user, model.Password);

            if (!createUserResult.Succeeded)
            {
                AddIdentityErrors(createUserResult);
                await transaction.RollbackAsync();
                return View(model);
            }

            if (model.Role == "Customer")
            {
                var customerProfile = new CustomerProfile
                {
                    UserId = user.Id,
                    FullName = model.FullName!.Trim(),
                    Governorate = model.Governorate!.Trim(),
                    Address = string.IsNullOrWhiteSpace(model.Address)
                        ? null
                        : model.Address.Trim()
                };

                _context.CustomerProfiles.Add(customerProfile);
            }
            else
            {
                savedLicensePath =
                    await SaveLicenseFileAsync(model.LicenseFile!);

                var company = new Company
                {
                    UserId = user.Id,
                    CompanyName = model.CompanyName!.Trim(),
                    RegistrationNumber = model.RegistrationNumber!.Trim(),
                    LicenseFile = savedLicensePath,
                    StatusId = 1 // Pending
                };

                _context.Companies.Add(company);

                await _context.SaveChangesAsync();

                if (model.Role == "EnergyCompany")
                {
                    _context.EnergyCompanyProfiles.Add(
                        new EnergyCompanyProfile
                        {
                            CompanyId = company.Id
                        });
                }
                else if (model.Role == "Supplier")
                {
                    _context.SupplierProfiles.Add(
                        new SupplierProfile
                        {
                            CompanyId = company.Id
                        });
                }
            }

            var addRoleResult =
                await _userManager.AddToRoleAsync(user, model.Role);

            if (!addRoleResult.Succeeded)
            {
                AddIdentityErrors(addRoleResult);
                await transaction.RollbackAsync();
                DeleteSavedLicenseFile(savedLicensePath);
                return View(model);
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            // إشعار الأدمن عند تسجيل حساب جديد
            if (model.Role == "Customer" ||
                model.Role == "EnergyCompany" ||
                model.Role == "Supplier")
            {
                try
                {
                    var notificationTitle = model.Role switch
                    {
                        "Customer" => "New Customer Registered",
                        "EnergyCompany" => "New Energy Company Registration",
                        "Supplier" => "New Supplier Registration",
                        _ => "New Account Registration"
                    };

                    var notificationMessage = model.Role switch
                    {
                        "Customer" =>
                            "A new customer account has been registered.",

                        "EnergyCompany" =>
                            "A new energy company account is waiting for admin review.",

                        "Supplier" =>
                            "A new supplier account is waiting for admin review.",

                        _ => "A new account has been registered."
                    };

                    await _notifications.CreateForRoleAsync(
                        "Admin",
                        new NotificationDraft(
                            notificationTitle,
                            notificationMessage,
                            "Info",
                            "Accounts",
                            RelatedEntityType:
                                model.Role == "Customer"
                                    ? "CustomerProfile"
                                    : "Company",
                            ActionUrl: Url.Action("Users", "Admin"),
                            EventKey: $"registration:{model.Role}:{user.Id}"));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Account {UserId} was created, but the admin notification could not be saved.",
                        user.Id);
                }
            }

            TempData["AccountMessage"] = model.Role == "Customer"
                ? "Your account was created successfully. You can now log in."
                : "Your company account was created and is waiting for Admin approval.";

            return RedirectToAction(nameof(Login));
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            DeleteSavedLicenseFile(savedLicensePath);

            _logger.LogError(
                ex,
                "Could not create account for {Email}.",
                model.Email);

            ModelState.AddModelError(
                string.Empty,
                "We could not create your account. Please try again.");

            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // توجيه كل مستخدم حسب نوع الحساب
    private IActionResult RedirectToRoleHome(string role)
    {
        return role switch
        {
            "Admin" => RedirectToAction("Dashboard", "Admin"),
            "Customer" => RedirectToAction("Dashboard", "Customer"),
            "EnergyCompany" => RedirectToAction("Dashboard", "EnergyCompany"),
            "Supplier" => RedirectToAction("Dashboard", "Supplier"),
            _ => RedirectToAction("Index", "Home")
        };
    }

    private string NormalizeJordanianPhoneNumber(string phoneNumber)
    {
        string cleanedPhone = phoneNumber
            .Replace(" ", "")
            .Replace("-", "")
            .Replace("(", "")
            .Replace(")", "");

        if (cleanedPhone.StartsWith("00962"))
            return "+" + cleanedPhone.Substring(2);

        if (cleanedPhone.StartsWith("962"))
            return "+" + cleanedPhone;

        if (cleanedPhone.StartsWith("07"))
            return "+962" + cleanedPhone.Substring(1);

        return cleanedPhone;
    }

    private void ValidateLicenseFile(IFormFile? file)
    {
        if (file == null)
            return;

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!AllowedLicenseExtensions.Contains(extension))
        {
            ModelState.AddModelError(
                nameof(RegisterViewModel.LicenseFile),
                "Only PDF, JPG and PNG files are allowed");
        }

        if (file.Length <= 0 || file.Length > MaximumLicenseSize)
        {
            ModelState.AddModelError(
                nameof(RegisterViewModel.LicenseFile),
                "The license file must be 5 MB or smaller");
        }
    }

    private async Task<string> SaveLicenseFileAsync(IFormFile file)
    {
        var uploadFolder = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "Uploads",
            "Licenses");

        Directory.CreateDirectory(uploadFolder);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var safeFileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(uploadFolder, safeFileName);

        await using var stream =
            new FileStream(fullPath, FileMode.CreateNew);

        await file.CopyToAsync(stream);

        return Path.Combine(
            "App_Data",
            "Uploads",
            "Licenses",
            safeFileName);
    }

    private void DeleteSavedLicenseFile(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return;

        var fullPath = Path.Combine(
            _environment.ContentRootPath,
            relativePath);

        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Please enter a valid email address."
            });
        }

        var user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null)
        {
            return Ok(new
            {
                success = false,
                message = "This email is not registered in our system."
            });
        }

        var token =
            await _userManager.GeneratePasswordResetTokenAsync(user);

        var resetLink = Url.Action(
            nameof(ResetPassword),
            "Account",
            new
            {
                email = user.Email,
                token = token
            },
            Request.Scheme
        );

        string emailMessage = $"""
        <h2>Reset Your ShamsTech Password</h2>
        <p>We received a request to reset your password.</p>
        <p>
            <a href="{System.Net.WebUtility.HtmlEncode(resetLink)}">
                Reset Password
            </a>
        </p>
        <p>If you did not request this, you can ignore this email.</p>
        """;

        await _emailSender.SendEmailAsync(
            user.Email!,
            "Reset Your ShamsTech Password",
            emailMessage
        );

        return Ok(new
        {
            success = true,
            message = "We have sent a password reset link. Please check your email."
        });
    }

    [HttpGet]
    public IActionResult ForgotPasswordConfirmation()
    {
        return View();
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(token))
            return BadRequest();

        var model = new ResetPasswordViewModel
        {
            Email = email,
            Token = token
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null)
            return RedirectToAction(nameof(ResetPasswordConfirmation));

        var result = await _userManager.ResetPasswordAsync(
            user,
            model.Token,
            model.Password
        );

        if (result.Succeeded)
            return RedirectToAction(nameof(ResetPasswordConfirmation));

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(
                string.Empty,
                error.Description);
        }

        return View(model);
    }

    [HttpGet]
    public IActionResult ResetPasswordConfirmation()
    {
        return View();
    }
}
