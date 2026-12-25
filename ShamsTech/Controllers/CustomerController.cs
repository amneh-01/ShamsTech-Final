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

namespace ShamsTech.Controllers;
// Customer home page

[Authorize(Roles = "Customer")]
public class CustomerController : Controller
{

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly WeatherService _weatherService;

    public CustomerController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment , WeatherService weatherService)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _weatherService = weatherService;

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
    }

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

        // 6. Change status to Cancelled
        request.StatusId = 6;

        // 7. Save changes
        await _context.SaveChangesAsync();

        TempData["RequestSuccess"] = "Your request has been cancelled successfully!";

        return RedirectToAction(nameof(MyRequests));
    }





    public IActionResult MaintenanceCleaning()
    {
        return View();
    }

    public IActionResult AIDiagnosis()
    {
        return View();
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

        TempData["RequestSuccess"] = "Request removed from your history successfully.";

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

    public IActionResult RoiCalculator()
    {
        return View();
    }
}
