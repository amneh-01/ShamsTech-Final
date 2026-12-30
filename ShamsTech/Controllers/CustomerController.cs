using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;
using ShamsTech.Services;
using ShamsTech.ViewModels;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using static System.Runtime.InteropServices.JavaScript.JSType;
using ShamsTech.Helpers;


namespace ShamsTech.Controllers;
// Customer home page

[Authorize(Roles = "Customer")]
public class CustomerController : Controller
{

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly WeatherService _weatherService;
    private readonly OllamaService _ollamaService;
    private readonly InverterManualService _inverterManualService;
    private readonly RoiCalculatorService _roiCalculatorService;
    private readonly INotificationService _notifications;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment , WeatherService weatherService, OllamaService ollamaService, InverterManualService inverterManualService, RoiCalculatorService roiCalculatorService, INotificationService notifications, ILogger<CustomerController> logger )
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _weatherService = weatherService;
        _ollamaService = ollamaService;
        _inverterManualService = inverterManualService;
        _roiCalculatorService = roiCalculatorService;
        _notifications = notifications;
        _logger = logger;

    }




    [HttpGet]
    public async Task<IActionResult> ReanalyzeWeather(int id)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        var record = await _weatherService.ReanalyzeExistingRecordAsync(id);

        if (record == null)
            return NotFound("Weather record not found.");

        return Json(new
        {
            record.Id,
            record.Governorate,
            record.WeatherDescription,
            record.SolarImpact,
            record.CleaningRecommendation,
            record.RecordedAt
        });
    }



    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == user.Id);

        if (customer == null)
            return NotFound();

        var weatherReport = await _context.WeatherRecords
            .AsNoTracking()
            .Where(w => w.Governorate == customer.Governorate)
            .OrderByDescending(w => w.RecordedAt)
            .FirstOrDefaultAsync();

        ViewBag.WeatherReport = weatherReport;

        // Customer's own published listings
        var listings = await _context.UsedListings
            .AsNoTracking()
            .Include(x => x.Images)
            .Include(x => x.ItemCondition)
            .Where(x => x.CustomerId == customer.Id && x.StatusId == 2)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        // Latest 4 marketplace listings from all sellers
        var latestMarketplaceListings = await _context.UsedListings
            .AsNoTracking()
            .Include(x => x.Images)
            .Include(x => x.ItemCondition)
            .Where(x => x.StatusId == 2 &&
                        (x.CustomerId == null || x.CustomerId != customer.Id))
            .OrderByDescending(x => x.CreatedAt)
            .Take(4)
            .ToListAsync();

        var model = new CreateUsedListingViewModel
        {
            Listings = listings,
            LatestMarketplaceListings = latestMarketplaceListings
        };

        return View(model);
    }

    // Keep this action because AccountController redirects Customer users to Dashboard.
    public IActionResult Dashboard()
    {
        return RedirectToAction(nameof(Index));
    }


    /////////////  Request   ///////////////
    [HttpGet]
    public async Task<IActionResult> RequestSolar(string service = "solar")
    {
        var allowedServices = new[] { "solar", "maintenance", "cleaning", "other" };

        service = service?.ToLowerInvariant() ?? "solar";

        if (!allowedServices.Contains(service))
            service = "solar";

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var profile = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == user.Id);

        if (profile == null)
            return NotFound();

        ViewBag.SelectedService = service;

        var governorate = profile.Governorate?.Trim() ?? "";

        var model = new RequestSolarViewModel
        {
            ServiceType = service,
            PhoneNumber = user.PhoneNumber ?? "",

            SolarGovernorate = governorate!,
            MaintenanceGovernorate = governorate!,
            CleaningGovernorate = governorate!,
            OtherGovernorate = governorate
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestSolar(RequestSolarViewModel model)
    {
        var service = model.ServiceType?.ToLowerInvariant();

        var requestTypes = new Dictionary<string, int>
    {
        { "solar", 1 },
        { "maintenance", 2 },
        { "cleaning", 3 },
        { "other", 4 }
    };

        if (service == null || !requestTypes.ContainsKey(service))
            return BadRequest();

        ViewBag.SelectedService = service;

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == user.Id);

        if (customer == null)
            return NotFound();

        // These values come from the signed-in user's profile on GET.
        // POST uses the submitted values for this request only; it does not update the profile.
        model.PhoneNumber = model.PhoneNumber?.Trim() ?? "";

        var governorate = service switch
        {
            "solar" => model.SolarGovernorate?.Trim(),
            "maintenance" => model.MaintenanceGovernorate?.Trim(),
            "cleaning" => model.CleaningGovernorate?.Trim(),
            "other" => model.OtherGovernorate?.Trim(),
            _ => null
        };

        // IMPORTANT: never create attachments, save files, or insert a request
        // until every server-side validation rule has passed.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var attachment = new RequestAttachment
            {
                CreatedAt = DateTime.UtcNow
            };

            if (service == "solar")
            {
                attachment.SystemType = model.SystemType;
                attachment.RoofType = model.RoofType;
                attachment.Details = model.AdditionalNotes;

                var billFiles = await SaveRequestFilesAsync(
                    model.SanadBills,
                    new[] { ".jpg", ".jpeg", ".png", ".pdf" });

                attachment.ElectricityBillImage =
                    JsonSerializer.Serialize(billFiles);
            }
            else if (service == "maintenance")
            {
                attachment.FaultDescription = model.FaultDescription;

                var issueFiles = await SaveRequestFilesAsync(
                    model.MaintenancePhotos,
                    new[] { ".jpg", ".jpeg", ".png" });

                attachment.IssueImage =
                    JsonSerializer.Serialize(issueFiles);

                attachment.Details =
                    model.PreferredDate?.ToString("yyyy-MM-dd");
            }
            else if (service == "cleaning")
            {
                attachment.NumberOfPanels = model.NumberOfPanels;
                attachment.PanelCapacity = model.PanelCapacity;
                attachment.Details = model.CleaningNotes;
            }
            else if (service == "other")
            {
                attachment.Category = model.OtherCategory;
                attachment.Details = model.OtherDescription;
            }

            var request = new ServiceRequest
            {
                CustomerId = customer.Id,
                RequestTypeId = requestTypes[service],
                Governorate = governorate!,
                ContactPhone = model.PhoneNumber,
                StatusId = 1,
                CreatedAt = DateTime.UtcNow,

                Description = service switch
                {
                    "solar" => model.AdditionalNotes,
                    "maintenance" => model.FaultDescription,
                    "cleaning" => model.CleaningNotes,
                    "other" => model.OtherDescription,
                    _ => null
                },

                Attachment = attachment
            };

            _context.ServiceRequests.Add(request);

            await _context.SaveChangesAsync();

            try
            {
                var today = DateTime.Today;
                var eligibleCompanyUserIds = await _context.Companies
                    .Where(c => c.StatusId == 2 && c.EnergyCompanyProfile != null &&
                        c.CompanySubscriptions.Any(s => s.StatusId == 2 && s.StartDate.Date <= today && s.EndDate.Date >= today &&
                            s.Payments.Any(p => p.PaymentStatusId == 2)))
                    .Select(c => c.UserId)
                    .Distinct()
                    .ToListAsync();
                await _notifications.CreateForUsersAsync(eligibleCompanyUserIds, new NotificationDraft(
                    "New service request", "A new customer service request is available.", "Info", "Requests",
                    request.Id, "ServiceRequest", "/EnergyCompany/Requests", $"request:{request.Id}:created"));
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Could not notify energy companies about request {RequestId}.", request.Id); }

            TempData["RequestSuccess"] =
                "Your request has been submitted successfully!";

            return RedirectToAction(nameof(MyRequests));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(model);
        }
    }


    ///////  save image  ///////
    private async Task<List<string>> SaveRequestFilesAsync(
    List<IFormFile> files,
    string[] allowedExtensions)
    {
        var savedPaths = new List<string>();

        var uploadFolder = Path.Combine(
            _environment.WebRootPath,
            "uploads",
            "requests");

        Directory.CreateDirectory(uploadFolder);

        foreach (var file in files)
        {
            if (file == null || file.Length == 0)
                continue;

            if (file.Length > 5 * 1024 * 1024)
                throw new InvalidOperationException(
                    "Each file must be smaller than 5 MB.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                throw new InvalidOperationException(
                    "One of the uploaded files has an unsupported format.");

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            savedPaths.Add($"/uploads/requests/{fileName}");
        }

        return savedPaths;
    }


    /*
    [HttpGet]
    public async Task<IActionResult> MyRequests()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        var profile = await _context.CustomerProfiles.FirstOrDefaultAsync(x => x.UserId == user.Id);
        if (profile == null) return NotFound();
        var requests = await _context.ServiceRequests.AsNoTracking().Where(x => x.CustomerId == profile.Id)
            .Include(x => x.RequestType).Include(x => x.Status).Include(x => x.Attachment).Include(x => x.Offers).ThenInclude(x => x.Company).ThenInclude(x => x.Company).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToListAsync();
        return View(requests);
    }*/


   
    [HttpGet]
    public async Task<IActionResult> RequestOffers(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var profile = await _context.CustomerProfiles
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (profile == null)
            return NotFound();

        var request = await _context.ServiceRequests
            .Include(x => x.Offers)
                .ThenInclude(x => x.Company)
                    .ThenInclude(x => x.Company)
                        .ThenInclude(x => x.User)

            .Include(x => x.Offers)
                .ThenInclude(x => x.TrackingSteps)
                    .ThenInclude(x => x.Status)

            .Include(x => x.Offers)
                .ThenInclude(x => x.Status)

            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.CustomerId == profile.Id);

        if (request == null)
            return NotFound();

        return View(request);
    }



    [HttpGet]
    public async Task<IActionResult> DownloadProposal(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Challenge();

        var profile = await _context.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (profile == null)
            return NotFound();

        var offer = await _context.ServiceOffers
            .AsNoTracking()
            .Include(x => x.Request)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Request.CustomerId == profile.Id);

        if (offer == null || string.IsNullOrWhiteSpace(offer.FileOffer))
            return NotFound();

        var uploadRoot = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "Uploads",
                "Proposals"));

        var fullPath = Path.GetFullPath(
            Path.Combine(_environment.ContentRootPath, offer.FileOffer));

        if (!fullPath.StartsWith(
                uploadRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase)
            || !System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        return PhysicalFile(
            fullPath,
            "application/pdf",
            Path.GetFileName(fullPath));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptOffer(int offerId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        var profile = await _context.CustomerProfiles.FirstOrDefaultAsync(x => x.UserId == user.Id);
        if (profile == null) return NotFound();
        var offer = await _context.ServiceOffers.Include(x => x.Request).FirstOrDefaultAsync(x => x.Id == offerId && x.Request.CustomerId == profile.Id);
        if (offer == null) return NotFound();
        if (offer.Request.StatusId != 1 && offer.Request.StatusId != 2) return BadRequest("This request is no longer open.");
        offer.Request.StatusId = 3;
        offer.StatusId = 2;
        var otherOffers = await _context.ServiceOffers.Where(x => x.RequestId == offer.RequestId && x.Id != offer.Id && x.StatusId == 1).ToListAsync();
        foreach (var other in otherOffers) other.StatusId = 3;
        await _context.SaveChangesAsync();
        try
        {
            var companyUserId = await _context.Companies
                .Where(x => x.Id == offer.CompanyId)
                .Select(x => x.UserId)
                .FirstOrDefaultAsync();
            if (!string.IsNullOrWhiteSpace(companyUserId))
                await _notifications.CreateForUserAsync(companyUserId, new NotificationDraft(
                    "Offer accepted", "The customer accepted your offer.", "Success", "Offers",
                    offer.Id, "ServiceOffer", "/EnergyCompany/Proposals", $"offer:{offer.Id}:accepted"));
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Could not notify the company about accepted offer {OfferId}.", offerId); }
        TempData["RequestSuccess"] = "Offer accepted. The selected company can now view the exact service location.";
        return RedirectToAction(nameof(MyRequests));
    }



    /////////////   Cancel Request  ////////////

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRequest(int id)
    {
        // 1. Get logged-in user ID
        var userId = _userManager.GetUserId(User);

        // 2. Find customer profile
        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (customer == null)
        {
            return NotFound();
        }

        // 3. Find the request
        var request = await _context.ServiceRequests
            .FirstOrDefaultAsync(r => r.Id == id && r.CustomerId == customer.Id);

        // 4. Check request exists
        if (request == null)
        {
            return NotFound();
        }

        // 5. Allow cancellation only for Pending or OffersReceived
        if (request.StatusId != 1 && request.StatusId != 2)
        {
            TempData["RequestError"] = "This request cannot be cancelled.";
            return RedirectToAction(nameof(MyRequests));
        }

        // Capture companies that already offered before the request is cancelled.
        var companyUserIds = await _context.ServiceOffers
            .Where(o => o.RequestId == request.Id)
            .Select(o => o.Company.Company.UserId)
            .Distinct()
            .ToListAsync();

        // 6. Change status to Cancelled
        request.StatusId = 6;

        // 7. Save changes
        await _context.SaveChangesAsync();

        try
        {
            await _notifications.CreateForUsersAsync(companyUserIds, new NotificationDraft(
                "Request cancelled", "A customer cancelled a request that you submitted an offer for.", "Warning", "Requests",
                request.Id, "ServiceRequest", "/EnergyCompany/Proposals", $"request:{request.Id}:cancelled"));
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Could not notify companies about cancelled request {RequestId}.", request.Id); }

        TempData["RequestSuccess"] = "Your request has been cancelled successfully!";

        return RedirectToAction(nameof(MyRequests));
    }





    public IActionResult MaintenanceCleaning()
    {
        return View();
    }


    ///////////////// //  AIDiagnosis //////////////////////
   
    public IActionResult AIDiagnosis()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AIDiagnosis(IFormFile inverterPhoto)
    {
        if (inverterPhoto == null || inverterPhoto.Length == 0)
        {
            return Json(new
            {
                success = false,
                message = "Please upload an inverter photo."
            });
        }

        if (inverterPhoto.Length > 5 * 1024 * 1024)
        {
            return Json(new
            {
                success = false,
                message = "Image size must not exceed 5 MB."
            });
        }

        var allowedTypes = new[]
        {
        "image/jpeg", "image/png", "image/webp"
    };

        if (!allowedTypes.Contains(inverterPhoto.ContentType))
        {
            return Json(new
            {
                success = false,
                message = "Please upload a JPG, PNG or WEBP image."
            });
        }

        // 1. Analyze the uploaded image
        var imageResult = await _ollamaService
            .AnalyzeInverterImageAsync(inverterPhoto);

        // 2. Check if the AI returned a result
        if (imageResult == null)
        {
            return Json(new
            {
                success = false,
                message = "Image analysis failed. Please try again."
            });
        }

        // 3. Validate the image
        if (!string.Equals(
            imageResult.ImageStatus?.Trim(),
            "Valid",
            StringComparison.OrdinalIgnoreCase))
        {
            string message = imageResult.ImageStatus?
                .Trim()
                .ToLowerInvariant() switch
            {
                "blurry" =>
                    "The image is blurry. Please upload a clearer photo.",

                "displayonly" =>
                    "Please upload a photo showing the inverter device, not only its display.",

                "unrelated" =>
                    "The uploaded image does not appear to show a solar inverter.",

                _ =>
                    "We could not confidently identify a solar inverter. Please upload a clearer photo of the device."
            };

            return Json(new
            {
                success = false,
                message
            });
        }

        // 4. Check if the error code was detected
        if (string.IsNullOrWhiteSpace(imageResult.ErrorCode) ||
            string.Equals(
                imageResult.ErrorCode?.Trim(),
                "Unknown",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                imageResult.ErrorCode?.Trim(),
                "Not detected",
                StringComparison.OrdinalIgnoreCase))
        {
            return Json(new
            {
                success = true,
                faultIdentified = false,
                brand = imageResult.Brand ?? "Unknown",
                model = imageResult.Model ?? "Unknown",
                errorCode = "Not detected",

                diagnosis =
                    "Fault Description:\n" +
                    "We could not read the error code from the uploaded image.\n\n" +

                    "Maintenance Request:\n" +
                    "Upload a clearer photo or submit a maintenance request " +
                    "through ShamsTech to receive proposals from certified " +
                    "energy companies.",

                message = "Image analyzed, but error code not detected."
            });
        }

        // 5. Search available inverter manuals
        var manualText = _inverterManualService
            .FindManualByErrorCode(
                imageResult.Brand,
                imageResult.ErrorCode
            );

        // 6. No matching manual text found
        if (string.IsNullOrWhiteSpace(manualText))
        {
            return Json(new
            {
                success = true,
                faultIdentified = false,
                brand = imageResult.Brand ?? "Unknown",
                model = imageResult.Model ?? "Unknown",
                errorCode = imageResult.ErrorCode,

                diagnosis =
                    "Fault Description:\n" +
                    "We could not identify this fault using " +
                    "the available inverter manuals.\n\n" +

                    "Maintenance Request:\n" +
                    "Please submit a maintenance request through " +
                    "ShamsTech to receive proposals from certified " +
                    "energy companies.",

                message = "Image analyzed, but fault not identified."
            });
        }

        // 7. Send the manual text to Ollama
        var prompt = $@"
You are an AI inverter fault diagnosis assistant for ShamsTech.

Brand: {imageResult.Brand}
Model: {imageResult.Model}
Error Code: {imageResult.ErrorCode}

Use ONLY the provided inverter manual text to explain the error code.

Return the diagnosis in the following format:

Fault Description:
Explain what the error code means.

Possible Causes:
List the possible causes mentioned in the manual.

Recommended Actions:
Provide only safe, basic user-level actions supported by the manual.
Do not provide electrical repair instructions.
Do not instruct the user to open the inverter or touch wiring.

Maintenance Request:
If the issue persists, submit a maintenance request through
ShamsTech to receive proposals from certified energy companies.

Important rules:
- Do not invent fault descriptions or causes.
- Do not assume the inverter model.
- If the manual does not clearly explain the error code,
  state that the fault could not be confirmed.
- If the model is unknown, do not present the fault as confirmed.
- Do not recommend contacting external support.
- Always end with the Maintenance Request section.
- Keep the response clear and easy to understand.

Manual text:
{manualText}
";

        var diagnosis = await _ollamaService
            .GenerateResponseAsync(prompt);

        // 8. Return the diagnosis
        return Json(new
        {
            success = true,
            brand = imageResult.Brand ?? "Unknown",
            model = imageResult.Model ?? "Unknown",
            errorCode = imageResult.ErrorCode,
            diagnosis,
            message = "Diagnosis analysis completed."
        });
    }


    /////////////  History  ///////////////
    public async Task<IActionResult> HistoryArchives()
    {
        // 1. Get logged-in user ID
        var userId = _userManager.GetUserId(User);

        // 2. Get customer profile
        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (customer == null)
        {
            return NotFound();
        }

        // 3. Get completed and cancelled requests
        var archivedRequests = await _context.ServiceRequests
    .Where(r => r.CustomerId == customer.Id &&
                (r.StatusId == 5 || r.StatusId == 6) &&
                !r.IsHiddenFromHistory)
    .Include(r => r.RequestType)
    .Include(r => r.Status)
    .Include(r => r.Attachment)
    .Include(r => r.Offers)
        .ThenInclude(o => o.Company)
            .ThenInclude(c => c.Company)
    .OrderByDescending(r => r.CreatedAt)
    .ToListAsync();



        // Get sold and deleted equipment listings
        var archivedSales = await _context.UsedListings
            .Where(x => x.CustomerId == customer.Id &&
                        (x.StatusId == 4 || x.StatusId == 5))
            .Include(x => x.Images)
            .Include(x => x.ItemCondition)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        ViewBag.Sales = archivedSales;


        return View(archivedRequests);
    }


    ///////////// Delete History  ///////////////
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HideRequestFromHistory(int id)
    {
        var userId = _userManager.GetUserId(User);

        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (customer == null)
        {
            return NotFound();
        }

        var request = await _context.ServiceRequests
            .FirstOrDefaultAsync(r =>
                r.Id == id &&
                r.CustomerId == customer.Id &&
                (r.StatusId == 5 || r.StatusId == 6));

        if (request == null)
        {
            return NotFound();
        }

        request.IsHiddenFromHistory = true;

        await _context.SaveChangesAsync();

        TempData["HistorySuccess"] = "Request removed from your history successfully.";

        return RedirectToAction(nameof(HistoryArchives));
    }


    /////////////  Profile  ///////////////

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return NotFound();

        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == user.Id);

        if (customer == null)
            return NotFound();

        ViewBag.FullName = customer.FullName;
        ViewBag.Governorate = customer.Governorate;
        ViewBag.Address = customer.Address;
        ViewBag.Email = user.Email;
        ViewBag.PhoneNumber = user.PhoneNumber;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(
     string fullName,
     string phoneNumber,
     string email,
     string governorate,
     string address)
    {
        // 1. Get current logged-in user
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return NotFound();

        // 2. Check email
        if (string.IsNullOrWhiteSpace(email) ||
            !new EmailAddressAttribute().IsValid(email))
        {
            TempData["ProfileError"] = "Invalid email format.";
            return RedirectToAction(nameof(Profile));
        }

        // Check if email is used by another account
        var existingEmail = await _userManager.FindByEmailAsync(email);

        if (existingEmail != null && existingEmail.Id != user.Id)
        {
            TempData["ProfileError"] = "Email already exists.";
            return RedirectToAction(nameof(Profile));
        }

        // 3. Check phone format
        if (string.IsNullOrWhiteSpace(phoneNumber) ||
            !Regex.IsMatch(phoneNumber, @"^(07[789]\d{7}|\+9627[789]\d{7})$"))
        {
            TempData["ProfileError"] = "Invalid Jordanian phone number.";
            return RedirectToAction(nameof(Profile));
        }

        // Check if phone is used by another account
        var existingPhone = await _userManager.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == phoneNumber);

        if (existingPhone != null && existingPhone.Id != user.Id)
        {
            TempData["ProfileError"] = "Phone number already exists.";
            return RedirectToAction(nameof(Profile));
        }

        // 4. Get customer profile from database
        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(c => c.UserId == user.Id);

        if (customer == null)
            return NotFound();

        // 5. Update email in AspNetUsers
        var emailResult = await _userManager.SetEmailAsync(user, email);

        if (!emailResult.Succeeded)
        {
            TempData["ProfileError"] = string.Join(", ",
                emailResult.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Profile));
        }

        // 6. Update phone in AspNetUsers
        var phoneResult = await _userManager.SetPhoneNumberAsync(user, phoneNumber);

        if (!phoneResult.Succeeded)
        {
            TempData["ProfileError"] = string.Join(", ",
                phoneResult.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Profile));
        }

        // 7. Update customer data
        customer.FullName = fullName;
        customer.Governorate = governorate;
        customer.Address = address;

        // 8. Save changes in database
        await _context.SaveChangesAsync();

        TempData["ProfileSuccess"] = "Your profile has been updated successfully!";

        return RedirectToAction(nameof(Profile));
    }




    public IActionResult BrowseMarket()
    {
        return View();
    }

    ////////////////////  UsedMarket ///////////////////
    [HttpGet]
    public async Task<IActionResult> UsedMarket()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var currentCustomerId = await _context.CustomerProfiles
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync();

        var products = await _context.UsedListings
            .AsNoTracking()
            .Where(x => x.StatusId == 2 &&
                        (currentCustomerId == null || x.CustomerId != currentCustomerId))
            .Include(x => x.Images)
            .Include(x => x.ItemCondition)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(products);
    }

    ////////////////////  UsedListingDetails ///////////////////

    [HttpGet]
    public async Task<IActionResult> UsedListingDetails(int id)
    {
        var listing = await _context.UsedListings
            .AsNoTracking()
            .Include(x => x.Images)
            .Include(x => x.ItemCondition)
            .Include(x => x.Customer)
            .Include(x => x.Company)
            .FirstOrDefaultAsync(x => x.Id == id && x.StatusId == 2);

        if (listing == null)
            return NotFound();

        return View(listing);
    }

    public IActionResult MarketHistory()
    {
        return View();
    }

    ////////////////////  Job ///////////////////
    [HttpGet]
    public async Task<IActionResult> JobOpportunities()
    {
        var jobs = await _context.JobPosts
            .AsNoTracking()
            .Include(x => x.JobType)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(jobs);
    }


    ////////////// RequestTracking/////////////////

    [HttpGet]
    public async Task<IActionResult> RequestTracking(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var offer = await _context.ServiceOffers
            .AsNoTracking()
            .Include(o => o.Request)
                .ThenInclude(r => r.Customer)
            .Include(o => o.Request)
                .ThenInclude(r => r.RequestType)
            .Include(o => o.Request)
                .ThenInclude(r => r.Status)
            .Include(o => o.Company)
                .ThenInclude(c => c.Company)
            .Include(o => o.TrackingSteps)
                .ThenInclude(t => t.Status)
            .FirstOrDefaultAsync(o =>
                o.RequestId == id &&
                o.Request.Customer.UserId == user.Id &&
                o.StatusId == 2 &&
                (o.Request.StatusId == 3 ||
                 o.Request.StatusId == 4 ||
                 o.Request.StatusId == 5));

        if (offer == null)
            return NotFound();

        ViewBag.TrackingStepNames =
            TrackingStepsHelper.GetTrackingSteps(
                offer.Request.RequestTypeId);

        return PartialView("_TrackingSidebar", offer);
    }


    [HttpGet]
    public async Task<IActionResult> MyRequests()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var profile = await _context.CustomerProfiles
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (profile == null) return NotFound();

        var requests = await _context.ServiceRequests
            .AsNoTracking()
            .Where(x => x.CustomerId == profile.Id)
            .Include(x => x.RequestType)
            .Include(x => x.Status)
            .Include(x => x.Attachment)
            .Include(x => x.Offers)
                .ThenInclude(x => x.Company)
                    .ThenInclude(x => x.Company)
            .Include(x => x.Offers)
                .ThenInclude(x => x.Status)
            .Include(x => x.Offers)
                .ThenInclude(x => x.TrackingSteps)
                    .ThenInclude(x => x.Status)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        return View(requests);
    }
    public IActionResult RoiCalculator()
    {
        return View();
    }


    ///////////////   EvaluateCompany //////////////////

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EvaluateCompany(
        int requestId,
        int rating,
        string? comment)
    {
        // 1. Get logged-in customer
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (customer == null)
            return NotFound();

        // 2. Validate rating
        if (rating < 1 || rating > 5)
        {
            TempData["RequestError"] = "Please select a rating between 1 and 5 stars.";
            return RedirectToAction(nameof(MyRequests));
        }

        // 3. Get the customer's request
        var request = await _context.ServiceRequests
            .FirstOrDefaultAsync(x =>
                x.Id == requestId &&
                x.CustomerId == customer.Id);

        if (request == null)
            return NotFound();

        // 4. Request must be under process
        if (request.StatusId != 4)
        {
            TempData["RequestError"] = "This service is not ready for evaluation.";
            return RedirectToAction(nameof(MyRequests));
        }

        // 5. Get the completed offer
        var completedOffer = await _context.ServiceOffers
            .FirstOrDefaultAsync(x =>
                x.RequestId == requestId &&
                x.StatusId == 1001);

        if (completedOffer == null)
        {
            TempData["RequestError"] = "The company has not completed this service yet.";
            return RedirectToAction(nameof(MyRequests));
        }

        // 6. Prevent duplicate evaluation
        var alreadyEvaluated = await _context.CompanyEvaluations
            .AnyAsync(x => x.RequestId == requestId);

        if (alreadyEvaluated)
        {
            TempData["RequestError"] = "You have already evaluated this company.";
            return RedirectToAction(nameof(MyRequests));
        }

        // 7. Validate and prepare comment
        comment = comment?.Trim();

        if (comment?.Length > 2000)
        {
            TempData["RequestError"] = "Your comment cannot exceed 2000 characters.";
            return RedirectToAction(nameof(MyRequests));
        }

        // 8. Create evaluation
        var evaluation = new CompanyEvaluation
        {
            CustomerId = customer.Id,
            CompanyId = completedOffer.CompanyId,
            RequestId = request.Id,
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment)
                ? null
                : comment,
            CreatedAt = DateTime.UtcNow
        };

        _context.CompanyEvaluations.Add(evaluation);

        // 9. Complete the request
        request.StatusId = 5;

        // Save evaluation and request status together
        await _context.SaveChangesAsync();

        TempData["EvaluationSuccess"] =
            "Thank you! Your evaluation has been submitted successfully.";

        return RedirectToAction(nameof(MyRequests));
    }





    //////////////  RoiCalculator  ///////////////
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CalculateRoi(
        [FromBody] RoiCalculatorViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                success = false,
                message = "Please enter valid bill and consumption values."
            });
        }

        var result = _roiCalculatorService.CalculateRecommendation(model);

        return Json(new
        {
            success = true,
            recommendedSystemKWp = result.RecommendedSystemKWp,
            roofAreaNeeded = result.RoofAreaNeeded,
            estimatedCost = result.EstimatedCost,
            yearlySavings = result.YearlySavings,
            paybackPeriod = result.PaybackPeriod
        });
    }





}
