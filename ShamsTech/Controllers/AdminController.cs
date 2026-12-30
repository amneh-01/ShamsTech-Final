
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.UI.Services;
using ShamsTech.Data;
using ShamsTech.Models;
using ShamsTech.ViewModels;
using ShamsTech.Services;

namespace ShamsTech.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<AdminController> _logger;
    private readonly INotificationService _notifications;
    private readonly IWebHostEnvironment _environment;

    public AdminController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment,
        IEmailSender emailSender,
        ILogger<AdminController> logger,
        INotificationService notifications)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _emailSender = emailSender;
        _logger = logger;
        _notifications = notifications;
    }

    public async Task<IActionResult> Dashboard()
    {
        var vm = new AdminDashboardViewModel
        {
            PendingListings = await _context.UsedListings.CountAsync(x => x.StatusId == 1),

            ActiveListings = await _context.UsedListings.CountAsync(x => x.StatusId == 2),

            TotalRevenue =
                (await _context.ListingPayments
                    .Where(x => x.PaymentStatusId == 2)
                    .SumAsync(x => (decimal?)x.Amount) ?? 0m)
                +
                (await _context.SubscriptionPayments
                    .Where(x => x.PaymentStatusId == 2)
                    .SumAsync(x => (decimal?)x.Amount) ?? 0m),

            TotalUsers = await _context.CustomerProfiles.CountAsync(),

            TotalCompanies = await _context.Companies.CountAsync(),

            LatestPendingListings = await _context.UsedListings
                .AsNoTracking()
                .Include(x => x.Customer)
                .Include(x => x.Company)
                .Where(x => x.StatusId == 1)
                .OrderByDescending(x => x.CreatedAt)
                .Take(8)
                .ToListAsync()
        };

        vm.TotalAccounts = vm.TotalUsers + vm.TotalCompanies;

        return View(vm);
    }

    public async Task<IActionResult> Users()
    {
        var vm = new AdminDashboardViewModel
        {
            Companies = await _context.Companies
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.Status)
                .OrderByDescending(x => x.Id)
                .ToListAsync(),

            Customers = await _context.CustomerProfiles
                .AsNoTracking()
                .Include(x => x.User)
                .OrderByDescending(x => x.Id)
                .ToListAsync()
        };

        var companyAccountTypes = new Dictionary<int, string>();

        foreach (var company in vm.Companies)
        {
            if (company.User == null)
                continue;

            var roles = await _userManager.GetRolesAsync(company.User);

            companyAccountTypes[company.Id] =
                roles.Contains("Supplier")
                    ? "Supplier"
                    : roles.Contains("EnergyCompany")
                        ? "EnergyCompany"
                        : "Unknown";
        }

        ViewBag.CompanyAccountTypes = companyAccountTypes;

        return View(vm);
    }

    public async Task<IActionResult> Marketplace()
    {
        var vm = new AdminDashboardViewModel
        {
            Listings = await _context.UsedListings
                .AsNoTracking()
                .Include(x => x.Customer)
                .Include(x => x.Company)
                .Include(x => x.Status)
                .Include(x => x.ItemCondition)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync()
        };

        return View(vm);
    }

    public async Task<IActionResult> Requests()
    {
        var vm = new AdminDashboardViewModel
        {
            Requests = await _context.ServiceRequests
                .AsNoTracking()
                .Include(x => x.Customer)
                .Include(x => x.RequestType)
                .Include(x => x.Status)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync()
        };

        return View(vm);
    }

    public async Task<IActionResult> FinancialReports()
    {
        var vm = new AdminDashboardViewModel
        {
            ListingPayments = await _context.ListingPayments
                .AsNoTracking()
                .Include(x => x.Listing)
                    .ThenInclude(x => x.Customer)
                        .ThenInclude(x => x.User)
                .Include(x => x.Listing)
                    .ThenInclude(x => x.Company)
                .Include(x => x.PaymentStatus)
                .OrderByDescending(x => x.PaymentDate)
                .ToListAsync(),

            SubscriptionPayments = await _context.SubscriptionPayments
                .AsNoTracking()
                .Include(x => x.Subscription)
                    .ThenInclude(x => x.Plan)
                .Include(x => x.Subscription)
                    .ThenInclude(x => x.Company)
                .Include(x => x.PaymentStatus)
                .OrderByDescending(x => x.PaymentDate)
                .ToListAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCompanyStatus(int id, int statusId)
    {
        if (statusId is < 1 or > 3)
            return BadRequest();

        var company = await _context.Companies.FindAsync(id);

        if (company == null)
            return NotFound();

        var wasApproved = company.StatusId == 2;

        company.StatusId = statusId;

        if (statusId == 2)
        {
            company.ApprovedAt = DateTime.UtcNow;
            company.ApprovedBy = _userManager.GetUserId(User);
        }
        else
        {
            company.ApprovedAt = null;
            company.ApprovedBy = null;
        }

        await _context.SaveChangesAsync();

        // Send one approval notification to the correct company account.
        if (statusId == 2 && !wasApproved)
        {
            try
            {
                var account = await _userManager.FindByIdAsync(company.UserId);

                if (account != null)
                {
                    if (await _userManager.IsInRoleAsync(account, "EnergyCompany"))
                    {
                        await _notifications.CreateForUserAsync(
                            company.UserId,
                            new NotificationDraft(
                                "Company account approved",
                                "Your Energy Company account has been approved.",
                                "Success",
                                "Accounts",
                                company.Id,
                                "Company",
                                "/CompanyAccess/Index",
                                $"company:{company.Id}:approved"));
                    }
                    else if (await _userManager.IsInRoleAsync(account, "Supplier"))
                    {
                        await _notifications.CreateForUserAsync(
                            company.UserId,
                            new NotificationDraft(
                                "Supplier account approved",
                                "Your Supplier account has been approved. You can now choose a subscription plan.",
                                "Success",
                                "Accounts",
                                company.Id,
                                "Company",
                                "/CompanyAccess/Index",
                                $"company:{company.Id}:approved"));
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Could not create approval notification for company {CompanyId}.",
                    company.Id);
            }
        }

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserAccess(string userId, bool blocked)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
            return NotFound();

        user.LockoutEnabled = true;
        user.LockoutEnd = blocked
            ? DateTimeOffset.UtcNow.AddYears(100)
            : null;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            TempData["AdminError"] =
                string.Join(" ", result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateListingStatus(int id, int statusId)
    {
        if (statusId is < 1 or > 5)
            return BadRequest();

        var listing = await _context.UsedListings.FindAsync(id);

        if (listing == null)
            return NotFound();

        var previousStatusId = listing.StatusId;

        listing.StatusId = statusId;

        await _context.SaveChangesAsync();

        if (previousStatusId != statusId && statusId is 2 or 3)
        {
            try
            {
                var ownerUserId = await _context.UsedListings
                    .Where(x => x.Id == id)
                    .Select(x =>
                        x.Customer != null
                            ? x.Customer.UserId
                            : x.Company != null
                                ? x.Company.UserId
                                : null)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(ownerUserId))
                {
                    await _notifications.CreateForUserAsync(
                        ownerUserId,
                        new NotificationDraft(
                            statusId == 2
                                ? "Listing approved"
                                : "Listing not approved",
                            statusId == 2
                                ? "Your marketplace listing is now published."
                                : "Your marketplace listing was not approved.",
                            statusId == 2 ? "Success" : "Warning",
                            "Marketplace",
                            id,
                            "UsedListing",
                            "/UsedListings/MyEquipment",
                            $"listing:{id}:status:{statusId}"));
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Could not create listing status notification for {ListingId}.",
                    id);
            }
        }

        return RedirectToAction(nameof(Marketplace));
    }

    /////////////////// Tender ///////////////////////

    private static bool IsValidTenderType(string? type)
    {
        return type is
            "Solar System Installation" or
            "Solar Panel Cleaning" or
            "Solar System Maintenance" or
            "Other";
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Tenders()
    {
        var tenders = await _context.TenderLinks
            .AsNoTracking()
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return View(tenders);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateTender(
        string? title,
        string? description,
        string? tenderType,
        string? externalURL,
        DateTime? closingDate)
    {
        if (string.IsNullOrWhiteSpace(title) ||
            !Uri.TryCreate(externalURL, UriKind.Absolute, out var url) ||
            (url.Scheme != "https" && url.Scheme != "http"))
        {
            TempData["Error"] = "Enter a title and a valid tender URL.";
            return RedirectToAction(nameof(Tenders));
        }

        if (!IsValidTenderType(tenderType))
        {
            TempData["Error"] = "Please select a valid tender type.";
            return RedirectToAction(nameof(Tenders));
        }

        var tender = new TenderLink
        {
            Title = title.Trim(),
            Description = description?.Trim(),
            TenderType = tenderType,
            ExternalURL = externalURL!.Trim(),
            ClosingDate = closingDate,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        _context.TenderLinks.Add(tender);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Tender added successfully.";

        return RedirectToAction(nameof(Tenders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditTender(
        int id,
        string? title,
        string? description,
        string? tenderType,
        string? externalURL,
        DateTime? closingDate)
    {
        var tender = await _context.TenderLinks.FindAsync(id);

        if (tender == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(title) ||
            !Uri.TryCreate(externalURL, UriKind.Absolute, out var url) ||
            (url.Scheme != "https" && url.Scheme != "http"))
        {
            TempData["Error"] = "Enter a title and a valid tender URL.";
            return RedirectToAction(nameof(Tenders));
        }

        if (!IsValidTenderType(tenderType))
        {
            TempData["Error"] = "Please select a valid tender type.";
            return RedirectToAction(nameof(Tenders));
        }

        tender.Title = title.Trim();
        tender.Description = description?.Trim();
        tender.TenderType = tenderType;
        tender.ExternalURL = externalURL!.Trim();
        tender.ClosingDate = closingDate;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Tender updated successfully.";

        return RedirectToAction(nameof(Tenders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetTenderStatus(
        int id,
        bool isActive)
    {
        var tender = await _context.TenderLinks.FindAsync(id);

        if (tender == null)
            return NotFound();

        if (isActive &&
            tender.ClosingDate.HasValue &&
            tender.ClosingDate.Value <= DateTime.Now)
        {
            TempData["Error"] =
                "Cannot activate an expired tender. Update the closing date first.";

            return RedirectToAction(nameof(Tenders));
        }

        tender.IsActive = isActive;

        await _context.SaveChangesAsync();

        TempData["Success"] = isActive
            ? "Tender activated successfully."
            : "Tender deactivated successfully.";

        return RedirectToAction(nameof(Tenders));
    }

    /////////////////// DownloadCompanyLicense ////////////////////

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DownloadCompanyLicense(int id)
    {
        var company = await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (company == null ||
            string.IsNullOrWhiteSpace(company.LicenseFile))
        {
            return NotFound();
        }

        var fileName = Path.GetFileName(company.LicenseFile);

        var fullPath = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "Uploads",
            "Licenses",
            fileName);

        if (!System.IO.File.Exists(fullPath))
            return NotFound();

        var contentType = Path.GetExtension(fileName)
            .ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };

        var downloadName =
            $"License_{company.Id}{Path.GetExtension(fileName)}";

        return PhysicalFile(fullPath, contentType, downloadName);
    }

    [HttpGet]
    public async Task<IActionResult> EvaluationCompany()
    {
        var evaluations = await _context.CompanyEvaluations
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Company)
                .ThenInclude(x => x.Company)
            .Include(x => x.Request)
                .ThenInclude(x => x.RequestType)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(evaluations);
    }

    [HttpGet]
    public async Task<IActionResult> EvaluationDetails(int id)
    {
        var evaluation = await _context.CompanyEvaluations
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Company)
                .ThenInclude(x => x.Company)
            .Include(x => x.Request)
                .ThenInclude(x => x.RequestType)
            .Include(x => x.Request)
                .ThenInclude(x => x.Status)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (evaluation == null)
            return NotFound();

        return View(evaluation);
    }
}
