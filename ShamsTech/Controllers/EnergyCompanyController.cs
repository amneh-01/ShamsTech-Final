using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;
using System.Security.Claims;
using System.Text.RegularExpressions;
using ShamsTech.Helpers;
using ShamsTech.Services;

namespace ShamsTech.Controllers;

[Authorize(Roles = "EnergyCompany")]
public class EnergyCompanyController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly INotificationService _notifications;
    private readonly ILogger<EnergyCompanyController> _logger;

    public EnergyCompanyController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment environment,
        INotificationService notifications,
        ILogger<EnergyCompanyController> logger)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _notifications = notifications;
        _logger = logger;
    }

    public override async Task OnActionExecutionAsync(
        ActionExecutingContext context,
        ActionExecutionDelegate next)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user != null)
        {
            ViewBag.CompanyName = await _context.Companies
                .AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .Select(x => x.CompanyName)
                .FirstOrDefaultAsync() ?? user.Email ?? "Energy Company";
        }

        await next();
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        ViewBag.CompanyName = company.CompanyName;
        ViewBag.CompanyStatus = company.Status?.Name;
        ViewBag.RequestCount = await _context.ServiceRequests.CountAsync();
        ViewBag.ProposalCount = await _context.ServiceOffers.CountAsync(x => x.CompanyId == company.Id);
        ViewBag.JobCount = await _context.JobPosts.CountAsync(x => x.CompanyId == company.Id);
        ViewBag.ListingCount = await _context.UsedListings.CountAsync(x => x.CompanyId == company.Id && x.StatusId == 2);

        ViewBag.LatestProposals = await _context.ServiceOffers
            .AsNoTracking()
            .Where(x => x.CompanyId == company.Id)
            .Include(x => x.Status)
            .Include(x => x.Request).ThenInclude(x => x.RequestType)
            .OrderByDescending(x => x.CreatedAt)
            .Take(2)
            .ToListAsync();

        var submittedRequestIds = await _context.ServiceOffers
      .AsNoTracking()
      .Where(x => x.CompanyId == company.Id)
      .Select(x => x.RequestId)
      .ToListAsync();

        ViewBag.SubmittedRequestIds = submittedRequestIds;

        ViewBag.LatestRequests = await _context.ServiceRequests
     .AsNoTracking()
     .Include(x => x.RequestType)
     .Include(x => x.Status)
     .Where(x =>
         x.Status.Name == "Pending" ||
         x.Status.Name == "OffersReceived")
     .OrderByDescending(x => x.CreatedAt)
     .Take(2)
     .ToListAsync();

        ViewBag.LatestTenders = await _context.TenderLinks
            .AsNoTracking()
            .Where(x => x.IsActive && (!x.ClosingDate.HasValue || x.ClosingDate.Value.Date >= DateTime.Today))
            .OrderBy(x => x.ClosingDate ?? DateTime.MaxValue)
            .ThenByDescending(x => x.CreatedAt)
            .Take(3)
            .ToListAsync();

        ViewBag.LatestListings = await _context.UsedListings
            .AsNoTracking()
            .Include(x => x.ItemCondition)
            .Include(x => x.Images)
            .OrderByDescending(x => x.CreatedAt)
            .Take(3)
            .ToListAsync();

        return View();
    }

    // Keep the old URL working for existing links/bookmarks.
    [HttpGet]
    public IActionResult Dashboard() => RedirectToAction(nameof(Index));

    [HttpGet]
    public async Task<IActionResult> Requests()
    {
        var requests = await _context.ServiceRequests
     .AsNoTracking()
     .Include(x => x.RequestType)
     .Include(x => x.Status)
     .Where(x =>
         x.Status.Name == "Pending" ||
         x.Status.Name == "OffersReceived")
     .OrderByDescending(x => x.CreatedAt)
     .ToListAsync();


        ViewBag.Requests = requests;
        ViewBag.Tenders = await _context.TenderLinks
            .AsNoTracking()
            .Where(x => x.IsActive && (!x.ClosingDate.HasValue || x.ClosingDate.Value.Date >= DateTime.Today))
            .OrderBy(x => x.ClosingDate ?? DateTime.MaxValue)
            .ThenByDescending(x => x.CreatedAt)
            .ToListAsync();
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> RequestDetails(int id)
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        var request = await _context.ServiceRequests
            .AsNoTracking()
            .Include(x => x.RequestType)
            .Include(x => x.Status)
            .Include(x => x.Attachment)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (request == null) return NotFound();

        // Check whether the current company has already submitted an offer.
        ViewBag.HasSubmittedProposal = await _context.ServiceOffers
            .AsNoTracking()
            .AnyAsync(x => x.RequestId == id && x.CompanyId == company.Id);

        ViewBag.Request = request;

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Proposals()
    {
        var company = await GetCurrentCompanyAsync();

        if (company == null)
            return NotFound();

        var proposals = await _context.ServiceOffers
            .AsNoTracking()
           .Where(x =>
    x.CompanyId == company.Id &&
    x.StatusId != 1001 &&
    x.Request.StatusId != 5)
            .Include(x => x.Status)
            .Include(x => x.Request)
                .ThenInclude(x => x.RequestType)
            .Include(x => x.Request)
                .ThenInclude(x => x.Customer)
            .Include(x => x.Request)
                .ThenInclude(x => x.Status)
            .Include(x => x.Request)
                .ThenInclude(x => x.Attachment)
            .Include(x => x.TrackingSteps)
    .ThenInclude(x => x.Status)
.Include(x => x.TrackingSteps)
    .ThenInclude(x => x.TrackingStep)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var activeTrackingSteps = await _context.TrackingSteps
     .AsNoTracking()
     .Where(x => x.IsActive)
     .OrderBy(x => x.StepOrder)
     .ToListAsync();

        ViewBag.TrackingStepNames = proposals.ToDictionary(
            offer => offer.Id,
            offer =>
            {
                // إذا التراكنق بدأ، اعرض أسماء الخطوات المرتبطة به
                if (offer.TrackingSteps.Any())
                {
                    return offer.TrackingSteps
                        .OrderBy(x => x.StepOrder)
                        .Select(x =>
                            x.TrackingStep?.StepName ??
                            activeTrackingSteps.FirstOrDefault(s =>
                                s.RequestTypeId == offer.Request.RequestTypeId &&
                                s.StepOrder == x.StepOrder)?.StepName ??
                            $"Step {x.StepOrder}")
                        .ToArray();
                }

                // إذا لم يبدأ التراكنق، اعرض الخطوات النشطة من قاعدة البيانات
                return activeTrackingSteps
                    .Where(x => x.RequestTypeId == offer.Request.RequestTypeId)
                    .Select(x => x.StepName)
                    .ToArray();
            }
        );

        ViewBag.Proposals = proposals;

        ViewBag.TrackingStatuses = await _context.TrackingStatuses
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync();

        return View();
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTracking(int trackingId, int statusId)
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        var step = await _context.ServiceTrackings
            .Include(x => x.Offer)
                .ThenInclude(x => x.Request)
            .FirstOrDefaultAsync(x =>
                x.Id == trackingId &&
                x.Offer.CompanyId == company.Id);

        if (step == null) return NotFound();

        // Only accepted offers in execution can update tracking.
        if (step.Offer.StatusId != 2 ||
            step.Offer.Request.StatusId != 4)
        {
            return BadRequest();
        }

        var status = await _context.TrackingStatuses
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == statusId);

        if (status == null)
        {
            TempData["TrackingError"] = "Choose a valid tracking status.";
            return RedirectToAction(nameof(Proposals));
        }

        // Prevent skipping previous steps.
        if (statusId == 3)
        {
            var previousStepsIncomplete =
                await _context.ServiceTrackings.AnyAsync(x =>
                    x.OfferId == step.OfferId &&
                    x.StepOrder < step.StepOrder &&
                    x.StatusId != 3);

            if (previousStepsIncomplete)
            {
                TempData["TrackingError"] =
                    "Complete previous steps first.";

                return RedirectToAction(nameof(Proposals));
            }
        }

        var previousStatusId = step.StatusId;

        step.StatusId = status.Id;
        step.UpdatedAt = DateTime.Now;
        step.CompletedAt = status.Id == 3
            ? DateTime.Now
            : null;

        await _context.SaveChangesAsync();

        // Check whether all tracking steps are completed.
        bool allCompleted = false;

        if (statusId == 3)
        {
            allCompleted = !await _context.ServiceTrackings
                .AnyAsync(x =>
                    x.OfferId == step.OfferId &&
                    x.StatusId != 3);
        }

        // Complete the offer, but keep the request InProgress.
        if (allCompleted)
        {
            step.Offer.StatusId = 1001;

            // Do NOT change Request.StatusId here.
            // It remains InProgress (4) until customer evaluation.

            await _context.SaveChangesAsync();
        }

        if (previousStatusId != status.Id)
        {
            try
            {
                var customerUserId = await _context.CustomerProfiles
                    .Where(x => x.Id == step.Offer.Request.CustomerId)
                    .Select(x => x.UserId)
                    .FirstOrDefaultAsync();

                if (!string.IsNullOrWhiteSpace(customerUserId))
                {
                    await _notifications.CreateForUserAsync(
                        customerUserId,
                        new NotificationDraft(
                            allCompleted
                                ? "Service completed"
                                : "Service tracking updated",

                            allCompleted
                                ? "The company completed all service tracking steps. You can now evaluate the company."
                                : "The company updated the tracking status of your request.",

                            "Success",
                            "Tracking",
                            step.OfferId,
                            "ServiceOffer",
                            "/Customer/MyRequests",
                            allCompleted
                                ? $"offer:{step.OfferId}:service-completed"
                                : $"tracking:{step.Id}:status:{status.Id}"
                        ));
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "Could not notify customer about tracking step {TrackingId}.",
                    trackingId);
            }
        }

        TempData["TrackingSuccess"] = allCompleted
            ? "All tracking steps completed. The offer is now completed."
            : "Tracking status updated.";

        return RedirectToAction(nameof(Proposals));
    }


    /////////////////// JOb /////////////////
    [HttpGet]
    public async Task<IActionResult> Jobs()
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        var jobs = await _context.JobPosts
            .AsNoTracking()
            .Where(x => x.CompanyId == company.Id)
            .Include(x => x.JobType)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        ViewBag.Jobs = jobs;
        ViewBag.JobTypes = await _context.JobTypes.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateJob(
        string? title,
        string? department,
        int jobTypeId,
        string? governorate,
        decimal? salary,
        string? contactEmail,
        string? description,
        string? requirements)
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        var hasEnergyProfile = await _context.EnergyCompanyProfiles
            .AnyAsync(x => x.CompanyId == company.Id);
        if (!hasEnergyProfile)
        {
            TempData["JobError"] = "Your Energy Company profile is not initialized.";
            return RedirectToAction(nameof(Jobs));
        }

        title = title?.Trim();
        contactEmail = contactEmail?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 150)
            return JobError("Enter a job title (up to 150 characters).");

        if (string.IsNullOrWhiteSpace(contactEmail) ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(contactEmail))
            return JobError("Enter a valid application email address.");

        if (salary.HasValue && salary.Value < 0)
            return JobError("Salary cannot be negative.");

        var jobTypeExists = await _context.JobTypes.AnyAsync(x => x.Id == jobTypeId);
        if (!jobTypeExists)
            return JobError("Select a valid employment type.");

        _context.JobPosts.Add(new JobPost
        {
            CompanyId = company.Id,
            Title = title,
            Department = string.IsNullOrWhiteSpace(department) ? null : department.Trim(),
            JobTypeId = jobTypeId,
            Governorate = string.IsNullOrWhiteSpace(governorate) ? null : governorate.Trim(),
            Salary = salary,
            ContactEmail = contactEmail,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Requirements = string.IsNullOrWhiteSpace(requirements) ? null : requirements.Trim(),
            CreatedAt = DateTime.Now
        });

        await _context.SaveChangesAsync();
        TempData["JobSuccess"] = "Your job opportunity has been published.";
        return RedirectToAction(nameof(Jobs));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteJob(int id)
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        var job = await _context.JobPosts
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == company.Id);
        if (job == null) return NotFound();

        _context.JobPosts.Remove(job);
        await _context.SaveChangesAsync();
        TempData["JobSuccess"] = "Your job opportunity has been deleted.";
        return RedirectToAction(nameof(Jobs));
    }


    ///////////////// UsedMarket/////////////////////
    [HttpGet]
    public async Task<IActionResult> UsedMarket()
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        var listings = await _context.UsedListings
            .AsNoTracking()
            .Include(x => x.ItemCondition)
            .Include(x => x.Status)
            .Include(x => x.Images)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        ViewBag.Listings = listings;
        ViewBag.CompanyId = company.Id;
        return View();
    }

    ///////////////  SubmitProposal  ////////////////////
    [HttpGet]
    public async Task<IActionResult> SubmitProposal(int? id)
    {
        if (!id.HasValue)
            return NotFound();

        var company = await GetCurrentCompanyAsync();
        if (company == null)
            return NotFound();

        var request = await _context.ServiceRequests
            .AsNoTracking()
            .Include(x => x.RequestType)
            .Include(x => x.Status)
            .Include(x => x.Attachment)
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.Id == id.Value);

        if (request == null)
            return NotFound();

        // Check whether the request is still accepting proposals.
        if (request.Status.Name != "Pending" &&
            request.Status.Name != "OffersReceived")
        {
            TempData["ProposalError"] =
                "This request is no longer accepting proposals.";

            return RedirectToAction(nameof(RequestDetails), new { id });
        }

        // Prevent the same company from submitting more than one proposal.
        var alreadySubmitted = await _context.ServiceOffers
            .AsNoTracking()
            .AnyAsync(x =>
                x.RequestId == id.Value &&
                x.CompanyId == company.Id);

        ViewBag.AlreadySubmitted = alreadySubmitted;

        ViewBag.Request = request;
        ViewBag.RequestId = id.Value;

        return View();
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitProposal(
        int requestId,
        decimal price,
        int? executionDays,
        DateTime? availableDate,
        string? notes,
        IFormFile? proposalFile)
    {
        var company = await GetCurrentCompanyAsync();

        if (company == null)
            return NotFound();

        // 1. Check Energy Company Profile
        var hasEnergyProfile = await _context.EnergyCompanyProfiles
            .AnyAsync(x => x.CompanyId == company.Id);

        if (!hasEnergyProfile)
        {
            TempData["ProposalError"] =
                "Your Energy Company profile is not fully initialized. Please contact the administrator.";

            return RedirectToAction(nameof(RequestDetails), new { id = requestId });
        }

        // 2. Get request with its type and status
        var request = await _context.ServiceRequests
            .Include(x => x.RequestType)
            .Include(x => x.Status)
            .FirstOrDefaultAsync(x => x.Id == requestId);

        if (request == null)
            return NotFound();

        // 3. Check whether the request accepts proposals
        if (request.Status.Name != "Pending" &&
            request.Status.Name != "OffersReceived")
        {
            TempData["ProposalError"] =
                "This request is no longer accepting proposals.";

            return RedirectToAction(nameof(RequestDetails), new { id = requestId });
        }

        // 4. Prevent duplicate proposals
        var alreadySubmitted = await _context.ServiceOffers
            .AnyAsync(x =>
                x.RequestId == requestId &&
                x.CompanyId == company.Id);

        if (alreadySubmitted)
        {
            TempData["ProposalError"] =
                "Your company has already submitted a proposal for this request.";

            return RedirectToAction(nameof(RequestDetails), new { id = requestId });
        }

        // 5. Determine request type
        var requestType = request.RequestType.Name;

        var isInstallation = requestType.Equals(
            "Installation",
            StringComparison.OrdinalIgnoreCase);

        var validRequestTypes = new[]
        {
        "Installation",
        "Maintenance",
        "Cleaning",
        "Other"
    };

        if (!validRequestTypes.Contains(
            requestType,
            StringComparer.OrdinalIgnoreCase))
        {
            TempData["ProposalError"] =
                "This request type is not supported.";

            return RedirectToAction(nameof(RequestDetails), new { id = requestId });
        }

        // 6. Validate offer price
        if (price <= 0)
        {
            TempData["ProposalError"] =
                "Enter a valid offer price greater than zero.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        // 7. Validate execution days for Installation only
        if (isInstallation)
        {
            if (!executionDays.HasValue ||
                executionDays.Value <= 0 ||
                executionDays.Value > 3650)
            {
                TempData["ProposalError"] =
                    "Enter a valid execution time between 1 and 3650 days.";

                return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
            }
        }
        else
        {
            // Other service types do not require execution days.
            executionDays = null;
        }

        // 8. Validate available start date
        if (!availableDate.HasValue)
        {
            TempData["ProposalError"] =
                "Please select an available start date.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        if (availableDate.Value.Date < DateTime.Today)
        {
            TempData["ProposalError"] =
                "The available start date cannot be in the past.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        // 9. Validate notes
        if (notes?.Length > 2000)
        {
            TempData["ProposalError"] =
                "Notes cannot exceed 2000 characters.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        // 10. Validate required PDF
        if (proposalFile == null || proposalFile.Length <= 0)
        {
            TempData["ProposalError"] =
                "Please upload your technical and financial proposal PDF.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        var extension = Path.GetExtension(proposalFile.FileName)
            .ToLowerInvariant();

        if (extension != ".pdf")
        {
            TempData["ProposalError"] =
                "Only PDF files are accepted.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        if (proposalFile.Length > 10 * 1024 * 1024)
        {
            TempData["ProposalError"] =
                "The PDF file cannot exceed 10 MB.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        // 11. Get initial offer status
        var initialStatus = await _context.OfferStatuses
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync();

        if (initialStatus == null)
        {
            TempData["ProposalError"] =
                "Offer statuses have not been configured in the database yet.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        // 12. Save PDF file
        var uploadRoot = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "Uploads",
            "Proposals");

        Directory.CreateDirectory(uploadRoot);

        var fileName = $"{Guid.NewGuid():N}.pdf";
        var fullPath = Path.Combine(uploadRoot, fileName);

        try
        {
            await using (var stream = new FileStream(
                fullPath,
                FileMode.CreateNew))
            {
                await proposalFile.CopyToAsync(stream);
            }

            var storedFile = Path.Combine(
                "App_Data",
                "Uploads",
                "Proposals",
                fileName);

            // 13. Create proposal
            var offer = new ServiceOffer
            {
                RequestId = requestId,
                CompanyId = company.Id,
                Price = price,
                ExecutionDays = executionDays,
                AvailableDate = availableDate.Value.Date,
                Notes = string.IsNullOrWhiteSpace(notes)
                    ? null
                    : notes.Trim(),
                FileOffer = storedFile,
                StatusId = initialStatus.Id,
                CreatedAt = DateTime.Now
            };

            _context.ServiceOffers.Add(offer);

            await _context.SaveChangesAsync();

            try
            {
                var customerUserId = await _context.CustomerProfiles
                    .Where(x => x.Id == request.CustomerId)
                    .Select(x => x.UserId)
                    .FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(customerUserId))
                    await _notifications.CreateForUserAsync(customerUserId, new NotificationDraft(
                        "New offer received", "A company submitted an offer for your service request.", "Info", "Offers",
                        offer.Id, "ServiceOffer", $"/Customer/RequestOffers/{offer.RequestId}", $"offer:{offer.Id}:submitted"));
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Could not notify customer about submitted offer {OfferId}.", offer.Id); }
        }
        catch
        {
            // Remove the uploaded file if saving the proposal fails.
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);

            TempData["ProposalError"] =
                "An error occurred while submitting your proposal. Please try again.";

            return RedirectToAction(nameof(SubmitProposal), new { id = requestId });
        }

        TempData["ProposalSuccess"] =
            "Your proposal has been submitted successfully.";

        return RedirectToAction(nameof(Proposals));
    }

    /////////// DownloadProposal ///////////////
    [HttpGet]
    public async Task<IActionResult> DownloadProposal(int id)
    {
        var company = await GetCurrentCompanyAsync();
        if (company == null) return NotFound();

        var offer = await _context.ServiceOffers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == company.Id);

        if (offer == null || string.IsNullOrWhiteSpace(offer.FileOffer))
            return NotFound();

        var root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "Uploads", "Proposals"));
        var fullPath = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, offer.FileOffer));

        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || !System.IO.File.Exists(fullPath))
            return NotFound();

        return PhysicalFile(fullPath, "application/pdf", Path.GetFileName(fullPath));
    }

    [HttpGet]
    public async Task<IActionResult> EquipmentCatalog()
    {
        return View();
    }




    // Profile fields are restricted to columns that actually exist in the current schema.
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var company = await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (company == null) return NotFound();

        ViewBag.CompanyName = company.CompanyName;
        ViewBag.RegistrationNumber = company.RegistrationNumber;
        ViewBag.Email = user.Email;
        ViewBag.PhoneNumber = user.PhoneNumber;
        ViewBag.Description = company.Description;
        ViewBag.LicenseFile = company.LicenseFile;

        var energyProfile = await _context.EnergyCompanyProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == company.Id);
        if (energyProfile != null)
        {
            ViewBag.CurrentSubscription = await _context.CompanySubscriptions
                .AsNoTracking()
                .Include(x => x.Plan)
                .Include(x => x.Status)
                .Where(x => x.CompanyId == energyProfile.CompanyId)
                .OrderByDescending(x => x.EndDate)
                .FirstOrDefaultAsync();
        }
        ViewBag.SubscriptionPlans = await _context.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(x => x.DurationMonths)
            .ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(
        string? companyName,
        string? registrationNumber,
        string? email,
        string? phoneNumber,
        string? description,
        IFormFile? licenseFile)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var company = await _context.Companies
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (company == null) return NotFound();

        companyName = companyName?.Trim();
        registrationNumber = registrationNumber?.Trim();
        email = email?.Trim();
        phoneNumber = NormalizeJordanianPhoneNumber(phoneNumber ?? string.Empty);

        if (string.IsNullOrWhiteSpace(companyName) || companyName.Length > 150)
            return ProfileError("Company name is required and must be 150 characters or fewer.");

        if (string.IsNullOrWhiteSpace(registrationNumber) || registrationNumber.Length > 50)
            return ProfileError("Commercial registration number is required and must be 50 characters or fewer.");

        if (string.IsNullOrWhiteSpace(email) ||
            !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            return ProfileError("Please enter a valid email address.");

        if (!Regex.IsMatch(phoneNumber, @"^\+9627[789]\d{7}$"))
            return ProfileError("Enter a valid Jordanian mobile number, for example 0791234567.");

        var emailOwner = await _userManager.FindByEmailAsync(email);
        if (emailOwner != null && emailOwner.Id != user.Id)
            return ProfileError("This email address is already used by another account.");

        var phoneOwner = await _userManager.Users
            .FirstOrDefaultAsync(x => x.PhoneNumber == phoneNumber && x.Id != user.Id);
        if (phoneOwner != null)
            return ProfileError("This phone number is already used by another account.");

        var registrationExists = await _context.Companies
            .AnyAsync(x => x.RegistrationNumber == registrationNumber && x.Id != company.Id);
        if (registrationExists)
            return ProfileError("This commercial registration number is already registered.");

        if (licenseFile != null)
        {
            var extension = Path.GetExtension(licenseFile.FileName).ToLowerInvariant();
            if (!new[] { ".pdf", ".jpg", ".jpeg", ".png" }.Contains(extension))
                return ProfileError("The license must be a PDF, JPG or PNG file.");

            if (licenseFile.Length <= 0 || licenseFile.Length > 5 * 1024 * 1024)
                return ProfileError("The license file must be 5 MB or smaller.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Registration uses the email as UserName, so keep both values synchronized.
        user.Email = email;
        user.UserName = email;
        user.PhoneNumber = phoneNumber;
        var identityUpdate = await _userManager.UpdateAsync(user);
        if (!identityUpdate.Succeeded)
        {
            await transaction.RollbackAsync();
            return ProfileError(string.Join(" ", identityUpdate.Errors.Select(x => x.Description)));
        }

        company.CompanyName = companyName;
        company.RegistrationNumber = registrationNumber;
        company.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        string? oldLicense = null;
        if (licenseFile != null)
        {
            var uploadRoot = Path.Combine(_environment.ContentRootPath, "App_Data", "Uploads", "Licenses");
            Directory.CreateDirectory(uploadRoot);

            var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(licenseFile.FileName).ToLowerInvariant()}";
            var fullPath = Path.Combine(uploadRoot, fileName);

            await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
                await licenseFile.CopyToAsync(stream);

            oldLicense = company.LicenseFile;
            company.LicenseFile = Path.Combine("App_Data", "Uploads", "Licenses", fileName);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        // Remove only the previous file inside the dedicated licenses folder.
        if (!string.IsNullOrWhiteSpace(oldLicense))
        {
            var licenseRoot = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "Uploads", "Licenses"));
            var oldPath = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, oldLicense));
            if (oldPath.StartsWith(licenseRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                && System.IO.File.Exists(oldPath))
                System.IO.File.Delete(oldPath);
        }

        TempData["ProfileSuccess"] = "Your company profile has been updated.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> DownloadLicense()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var company = await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (company == null || string.IsNullOrWhiteSpace(company.LicenseFile))
            return NotFound();

        var root = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "Uploads", "Licenses"));
        var fullPath = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, company.LicenseFile));

        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
            || !System.IO.File.Exists(fullPath))
            return NotFound();

        var contentType = Path.GetExtension(fullPath).Equals(".pdf", StringComparison.OrdinalIgnoreCase)
            ? "application/pdf"
            : "application/octet-stream";

        return PhysicalFile(fullPath, contentType, Path.GetFileName(fullPath));
    }

    private async Task<Company?> GetCurrentCompanyAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return null;

        return await _context.Companies
            .Include(x => x.Status)
            .FirstOrDefaultAsync(x => x.UserId == user.Id);
    }

    private IActionResult ProfileError(string message)
    {
        TempData["ProfileError"] = message;
        return RedirectToAction(nameof(Profile));
    }

    private IActionResult JobError(string message)
    {
        TempData["JobError"] = message;
        return RedirectToAction(nameof(Jobs));
    }

    private static string NormalizeJordanianPhoneNumber(string phoneNumber)
    {
        var cleaned = Regex.Replace(phoneNumber, @"[\s()-]", "");
        if (cleaned.StartsWith("00962")) return "+" + cleaned[2..];
        if (cleaned.StartsWith("962")) return "+" + cleaned;
        if (cleaned.StartsWith("07")) return "+962" + cleaned[1..];
        return cleaned;
    }



    ///////////// History ///////////////
    [HttpGet]
    public async Task<IActionResult> HistoryArchives()
    {
        var company = await GetCurrentCompanyAsync();

        if (company == null)
            return NotFound();

        var energyProfile = await _context.EnergyCompanyProfiles
            .FirstOrDefaultAsync(x => x.CompanyId == company.Id);

        if (energyProfile == null)
            return NotFound();

        ViewBag.CompanyId = energyProfile.CompanyId;

        // Keep the existing archive conditions.
        var archivedRequests = await _context.ServiceRequests
            .Where(r =>
                r.Offers.Any(o =>
                    o.CompanyId == energyProfile.CompanyId &&
                    o.StatusId == 1001 &&
                    !o.IsHiddenFromCompanyHistory))
            .Include(r => r.Customer)
            .Include(r => r.RequestType)
            .Include(r => r.Status)
            .Include(r => r.Attachment)
            .Include(r => r.Offers)
                .ThenInclude(o => o.Company)
                    .ThenInclude(c => c.Company)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        // Load evaluations for the archived requests.
        var requestIds = archivedRequests
            .Select(r => r.Id)
            .ToList();

        var evaluations = await _context.CompanyEvaluations
            .AsNoTracking()
            .Where(e =>
                e.CompanyId == energyProfile.CompanyId &&
                requestIds.Contains(e.RequestId))
            .ToDictionaryAsync(e => e.RequestId);

        ViewBag.Evaluations = evaluations;

        // Keep Sales History query unchanged.
        var archivedSales = await _context.UsedListings
            .Where(x =>
                x.CompanyId == company.Id &&
                (x.StatusId == 4 || x.StatusId == 5) &&
                !x.IsHiddenFromCompanyHistory)
            .Include(x => x.Images)
            .Include(x => x.ItemCondition)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        ViewBag.Sales = archivedSales;

        return View(archivedRequests);
    }
    ///////////// Delete History ///////////////
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HideSaleFromHistory(int id)
    {
        var company = await GetCurrentCompanyAsync();

        if (company == null)
            return NotFound();

        var listing = await _context.UsedListings
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.CompanyId == company.Id);

        if (listing == null)
            return NotFound();

        listing.IsHiddenFromCompanyHistory = true;

        await _context.SaveChangesAsync();

        TempData["RequestSuccess"] = "Product removed from sales history successfully.";

        return RedirectToAction(nameof(HistoryArchives));
    }



    ///////////////// Tenders //////////////////////////

    [HttpGet]
    [Authorize(Roles = "EnergyCompany")]
    public async Task<IActionResult> Tenders()
    {
        var today = DateTime.Today;

        var tenders = await _context.TenderLinks
      .Where(t => t.IsActive &&
          (!t.ClosingDate.HasValue ||
           t.ClosingDate.Value > DateTime.Now))
      .OrderByDescending(t => t.CreatedAt)
      .ToListAsync();

        return View(tenders);
    }



    ///////////////// Tracking  //////////////////////////


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartTracking(int offerId)
    {
        var userId = User.FindFirstValue(
            System.Security.Claims.ClaimTypes.NameIdentifier);

        if (userId == null)
            return Unauthorized();

        var offer = await _context.ServiceOffers
            .Include(o => o.Request)
            .Include(o => o.Company)
                .ThenInclude(c => c.Company)
            .Include(o => o.TrackingSteps)
            .FirstOrDefaultAsync(o =>
                o.Id == offerId &&
                o.Company.Company.UserId == userId);

        if (offer == null)
            return NotFound();

        // Only accepted offers can start tracking
        if (offer.StatusId != 2 || offer.Request.StatusId != 3)
            return BadRequest();

        // Prevent duplicate tracking steps
        if (offer.TrackingSteps.Any())
            return BadRequest();

        var steps = await _context.TrackingSteps
    .Where(x =>
        x.RequestTypeId == offer.Request.RequestTypeId &&
        x.IsActive)
    .OrderBy(x => x.StepOrder)
    .ToListAsync();

        if (!steps.Any())
            return BadRequest("No tracking steps found for this service.");

        foreach (var step in steps)
        {
            _context.ServiceTrackings.Add(new ServiceTracking
            {
                OfferId = offer.Id,
                TrackingStepId = step.Id,
                StepOrder = step.StepOrder,
                StatusId = 1,
                UpdatedAt = DateTime.Now
            });
        }

        // Request becomes InProgress
        offer.Request.StatusId = 4;

        await _context.SaveChangesAsync();

        try
        {
            var customerUserId = await _context.CustomerProfiles
                .Where(x => x.Id == offer.Request.CustomerId)
                .Select(x => x.UserId)
                .FirstOrDefaultAsync();
            if (!string.IsNullOrWhiteSpace(customerUserId))
                await _notifications.CreateForUserAsync(customerUserId, new NotificationDraft(
                    "Service started", "The company started work on your accepted request.", "Info", "Tracking",
                    offer.Id, "ServiceOffer", "/Customer/MyRequests", $"offer:{offer.Id}:tracking-started"));
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Could not notify customer about tracking start for offer {OfferId}.", offerId); }



        return RedirectToAction("Proposals");
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteTrackingStep(int trackingId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId == null)
            return Unauthorized();

        var tracking = await _context.ServiceTrackings
            .Include(t => t.Offer)
                .ThenInclude(o => o.Request)
            .Include(t => t.Offer)
                .ThenInclude(o => o.Company)
                    .ThenInclude(c => c.Company)
            .FirstOrDefaultAsync(t =>
                t.Id == trackingId &&
                t.Offer.Company.Company.UserId == userId);

        if (tracking == null)
            return NotFound();

        if (tracking.Offer.StatusId != 2 ||
            tracking.Offer.Request.StatusId != 4)
            return BadRequest();

        if (tracking.StatusId == 3)
            return BadRequest();

        bool previousStepsIncomplete =
            await _context.ServiceTrackings.AnyAsync(t =>
                t.OfferId == tracking.OfferId &&
                t.StepOrder < tracking.StepOrder &&
                t.StatusId != 3);

        if (previousStepsIncomplete)
            return BadRequest("Complete previous steps first.");

        tracking.StatusId = 3;
        tracking.UpdatedAt = DateTime.Now;
        tracking.CompletedAt = DateTime.Now;

        bool allCompleted =
            !await _context.ServiceTrackings.AnyAsync(t =>
                t.OfferId == tracking.OfferId &&
                t.Id != tracking.Id &&
                t.StatusId != 3);

        if (allCompleted)
            tracking.Offer.StatusId = 1001;

        await _context.SaveChangesAsync();

        try
        {
            var customerUserId = await _context.CustomerProfiles
                .Where(x => x.Id == tracking.Offer.Request.CustomerId)
                .Select(x => x.UserId)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrWhiteSpace(customerUserId))
            {
                await _notifications.CreateForUserAsync(
                    customerUserId,
                    new NotificationDraft(
                        allCompleted
                            ? "Service completed"
                            : "Tracking step completed",
                        allCompleted
                            ? "The company completed all tracking steps. You can now evaluate the company."
                            : "The company completed a tracking step.",
                        "Success",
                        "Tracking",
                        tracking.OfferId,
                        "ServiceOffer",
                        "/Customer/MyRequests",
                        allCompleted
                            ? $"offer:{tracking.OfferId}:service-completed"
                            : $"tracking:{tracking.Id}:completed"
                    ));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Could not notify customer about tracking step {TrackingId}.",
                trackingId);
        }

        return RedirectToAction(nameof(Proposals));
    }

}