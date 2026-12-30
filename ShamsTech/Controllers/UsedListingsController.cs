
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;
using ShamsTech.ViewModels;
using Microsoft.AspNetCore.Hosting;
using ShamsTech.Services;


namespace ShamsTech.Controllers;

[Authorize(Roles = "Customer,EnergyCompany")]
public class UsedListingsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment;
    private readonly PayPalService _payPalService;
    private readonly INotificationService _notifications;
    private readonly ILogger<UsedListingsController> _logger;

    public UsedListingsController( ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment, PayPalService payPalService, INotificationService notifications, ILogger<UsedListingsController> logger)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
        _payPalService = payPalService;
        _notifications = notifications;
        _logger = logger;
    }

    // Display the shared marketplace section
    [HttpGet]
    public async Task<IActionResult> Marketplace()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        return PartialView("Marketplace");
  
    
     }



    ///////////////   MyEquipment //////////////////
    [HttpGet]
    public async Task<IActionResult> MyEquipment()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        List<UsedListing> listings;

        if (User.IsInRole("Customer"))
        {
            var customer = await _context.CustomerProfiles
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (customer == null)
                return NotFound();

            listings = await _context.UsedListings
                .Include(x => x.Images)
                .Include(x => x.ItemCondition)
                .Where(x => x.CustomerId == customer.Id && x.StatusId == 2)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            var company = await _context.Companies
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (company == null)
                return NotFound();

            listings = await _context.UsedListings
                .Include(x => x.Images)
                .Include(x => x.ItemCondition)
                .Where(x => x.CompanyId == company.Id && x.StatusId == 2)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
        }
        else
        {
            return Forbid();
        }

        var model = new CreateUsedListingViewModel
        {
            Listings = listings
        };

        return View(model);
    }

    ////////////  CREATE  /////////////


    [HttpGet]
    public async Task<IActionResult> PayWithPayPal(int paymentId)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var payment = await _context.ListingPayments
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x => x.Id == paymentId);

        if (payment == null)
            return NotFound();

        bool isOwner = false;

        if (User.IsInRole("Customer"))
        {
            isOwner = await _context.CustomerProfiles.AnyAsync(x =>
                x.UserId == user.Id &&
                x.Id == payment.Listing.CustomerId);
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            isOwner = await _context.Companies.AnyAsync(x =>
                x.UserId == user.Id &&
                x.Id == payment.Listing.CompanyId);
        }

        if (!isOwner)
            return Forbid();

        if (payment.PaymentStatusId != 1 ||
            payment.Listing.StatusId != 1)
            return BadRequest("Payment is not pending.");

        var clientId = HttpContext.RequestServices
            .GetRequiredService<IConfiguration>()["PayPal:ClientId"];

        ViewBag.PaymentId = payment.Id;
        ViewBag.Amount = payment.Amount;
        ViewBag.PayPalClientId = clientId;

        return View("PayWithPayPal");
    }




    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUsedListingViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        int? customerId = null;
        int? companyId = null;

        // Identify the listing owner
        if (User.IsInRole("Customer"))
        {
            var customer = await _context.CustomerProfiles
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (customer == null)
                return NotFound("Customer profile not found.");

            customerId = customer.Id;
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            var company = await _context.Companies
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (company == null)
                return NotFound("Company profile not found.");

            companyId = company.Id;
        }
        else
        {
            return Forbid();
        }

        // Validate form
        if (!ModelState.IsValid)
        {
            var listings = await _context.UsedListings
                .Include(x => x.Images)
                .Include(x => x.ItemCondition)
                .Where(x =>
                    (customerId != null && x.CustomerId == customerId) ||
                    (companyId != null && x.CompanyId == companyId))
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            model.Listings = listings;

            ViewBag.OpenAddItemModal = true;

            return View("MyEquipment", model);
        }

        // Check if this is the owner's first listing
        bool isFirstListing = !await _context.UsedListings
            .AnyAsync(x =>
                (customerId != null && x.CustomerId == customerId) ||
                (companyId != null && x.CompanyId == companyId));

        decimal commission = isFirstListing
            ? 0
            : model.Price * 0.05m;

        var listing = new UsedListing
        {
            CustomerId = customerId,
            CompanyId = companyId,

            ItemName = model.ItemName,
            Governorate = model.Governorate,
            ContactPhone = model.ContactPhone,
            Price = model.Price,
            ItemConditionId = model.ItemConditionId,
            UsagePeriod = model.UsagePeriod,
            Description = model.Description,
            HasWarranty = model.HasWarranty ?? false,

            IsFreeListing = isFirstListing,
            CommissionAmount = commission,

            StatusId = isFirstListing ? 2 : 1,
            CreatedAt = DateTime.Now
        };

        _context.UsedListings.Add(listing);

        await _context.SaveChangesAsync();

        // Save uploaded photos
        if (model.Photos != null && model.Photos.Any())
        {
            var uploadFolder = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "used-listings"
            );

            Directory.CreateDirectory(uploadFolder);

            foreach (var photo in model.Photos)
            {
                if (photo == null || photo.Length == 0)
                    continue;

                var extension = Path.GetExtension(photo.FileName)
                    .ToLowerInvariant();

                var allowedExtensions = new[]
                {
                ".jpg", ".jpeg", ".png", ".webp"
            };

                if (!allowedExtensions.Contains(extension))
                    continue;

                var fileName = Guid.NewGuid().ToString() + extension;

                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await photo.CopyToAsync(stream);
                }

                _context.UsedListingImages.Add(new UsedListingImage
                {
                    ListingId = listing.Id,
                    ImagePath = "/uploads/used-listings/" + fileName
                });
            }
        }

        // Create payment record for paid listings
        if (!isFirstListing)
        {
            var payment = new ListingPayment
            {
                ListingId = listing.Id,
                Amount = commission,
                PaymentStatusId = 1
            };

            _context.ListingPayments.Add(payment);
        }

        await _context.SaveChangesAsync();

        try
        {
            await _notifications.CreateForRoleAsync("Admin", new NotificationDraft(
                "New marketplace listing", "A new marketplace listing was submitted.", "Info", "Marketplace",
                listing.Id, "UsedListing", "/Admin/Marketplace", $"listing:{listing.Id}:submitted"));
        }
        catch (Exception ex) { _logger.LogWarning(ex, "Could not notify admins about listing {ListingId}.", listing.Id); }

        // First listing is free
        if (isFirstListing)
        {
            TempData["SuccessMessage"] =
                "Your first listing has been published successfully!";

            return RedirectToAction(nameof(MyEquipment));
        }

        // Redirect to PayPal for other listings
        var createdPayment = await _context.ListingPayments
            .Where(x => x.ListingId == listing.Id)
            .OrderByDescending(x => x.Id)
            .FirstAsync();

        return RedirectToAction(
            nameof(PayWithPayPal),
            new { paymentId = createdPayment.Id }
        );
    }




    [HttpGet]
    public async Task<IActionResult> PayPalSuccess(string token)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (string.IsNullOrWhiteSpace(token))
            return BadRequest("PayPal order ID is missing.");

        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (customer == null)
            return NotFound();

        // Find the payment using PayPal's order ID
        var payment = await _context.ListingPayments
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x =>
                x.PayPalOrderId == token &&
                x.Listing.CustomerId == customer.Id);

        if (payment == null)
            return NotFound("Payment not found.");

        // Prevent processing an already completed payment again
        if (payment.PaymentStatusId == 2)
        {
            TempData["SuccessMessage"] =
                "Your payment was already completed.";

            return RedirectToAction(nameof(MyEquipment));
        }

        if (payment.PaymentStatusId != 1 ||
            payment.Listing.StatusId != 1)
        {
            return BadRequest("This payment cannot be processed.");
        }

        try
        {
            // Convert the saved JOD amount to USD
            decimal expectedUsd = Math.Round(
                payment.Amount * 1.41m, 2
            );

            // Capture and verify the payment with PayPal
            bool isSuccessful =
                await _payPalService.CaptureOrderAndVerifyAsync(
                    token,
                    expectedUsd,
                    "USD"
                );

            if (!isSuccessful)
            {
                TempData["ErrorMessage"] =
                    "Payment could not be verified. Your listing is still pending.";

                return RedirectToAction(nameof(MyEquipment));
            }

            // Payment is confirmed
            payment.PaymentStatusId = 2;
            payment.PaymentDate = DateTime.Now;

            // Publish the listing
            payment.Listing.StatusId = 2;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Payment completed successfully! Your listing is now published.";

            return RedirectToAction(nameof(MyEquipment));
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] =
                "An error occurred while confirming your payment. Please contact support.";

            return RedirectToAction(nameof(MyEquipment));
        }
    }



    [HttpGet]
    public async Task<IActionResult> PayPalCancel(int paymentId)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        var customer = await _context.CustomerProfiles
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        if (customer == null)
            return NotFound();

        var payment = await _context.ListingPayments
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x =>
                x.Id == paymentId &&
                x.Listing.CustomerId == customer.Id);

        if (payment == null)
            return NotFound();

        TempData["ErrorMessage"] =
            "Payment was cancelled. Your listing is still waiting for payment.";

        return RedirectToAction(nameof(MyEquipment));
    }





    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePayPalOrder(int paymentId)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        var payment = await _context.ListingPayments
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x => x.Id == paymentId);

        if (payment == null)
            return NotFound();

        bool isOwner = false;

        if (User.IsInRole("Customer"))
        {
            isOwner = await _context.CustomerProfiles.AnyAsync(x =>
                x.UserId == user.Id &&
                x.Id == payment.Listing.CustomerId);
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            isOwner = await _context.Companies.AnyAsync(x =>
                x.UserId == user.Id &&
                x.Id == payment.Listing.CompanyId);
        }

        if (!isOwner)
            return Forbid();

        if (payment.PaymentStatusId != 1 ||
            payment.Listing.StatusId != 1)
        {
            return BadRequest(new
            {
                message = "Payment is not pending."
            });
        }

        var rateText = HttpContext.RequestServices
            .GetRequiredService<IConfiguration>()["PayPal:JodToUsdRate"];

        if (!decimal.TryParse(
            rateText,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out var rate) || rate <= 0)
        {
            return StatusCode(500, new
            {
                message = "Invalid currency conversion rate."
            });
        }

        var amountUsd = Math.Round(
            payment.Amount * rate,
            2,
            MidpointRounding.AwayFromZero);

        try
        {
            var orderId = await _payPalService.CreatePopupOrderAsync(
                amountUsd, "USD");

            payment.PayPalOrderId = orderId;

            await _context.SaveChangesAsync();

            return Json(new { id = orderId });
        }
        catch
        {
            return StatusCode(500, new
            {
                message = "Could not create PayPal order."
            });
        }
    }



    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapturePayPalOrder(
        int paymentId,
        string orderId)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Unauthorized();

        var payment = await _context.ListingPayments
            .Include(x => x.Listing)
            .FirstOrDefaultAsync(x => x.Id == paymentId);

        if (payment == null)
            return NotFound();

        bool isOwner = false;

        if (User.IsInRole("Customer"))
        {
            isOwner = await _context.CustomerProfiles.AnyAsync(x =>
                x.UserId == user.Id &&
                x.Id == payment.Listing.CustomerId);
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            isOwner = await _context.Companies.AnyAsync(x =>
                x.UserId == user.Id &&
                x.Id == payment.Listing.CompanyId);
        }

        if (!isOwner)
            return Forbid();

        if (payment.PaymentStatusId != 1 ||
            payment.Listing.StatusId != 1 ||
            string.IsNullOrWhiteSpace(payment.PayPalOrderId) ||
            payment.PayPalOrderId != orderId)
        {
            return BadRequest(new
            {
                success = false,
                message = "Invalid or already processed payment."
            });
        }

        var rateText = HttpContext.RequestServices
            .GetRequiredService<IConfiguration>()["PayPal:JodToUsdRate"];

        if (!decimal.TryParse(
            rateText,
            System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture,
            out var rate) || rate <= 0)
        {
            return StatusCode(500, new
            {
                success = false,
                message = "Invalid currency conversion rate."
            });
        }

        var amountUsd = Math.Round(
            payment.Amount * rate,
            2,
            MidpointRounding.AwayFromZero);

        try
        {
            var isPaid = await _payPalService.CaptureOrderAndVerifyAsync(
                orderId, amountUsd, "USD");

            if (!isPaid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "PayPal could not verify the payment."
                });
            }

            payment.PaymentStatusId = 2;
            payment.PaymentDate = DateTime.Now;
            payment.Listing.StatusId = 2;

            await _context.SaveChangesAsync();

            TempData["PaymentSuccess"] = "Payment completed successfully!";

            return Json(new
            {
                success = true,
                redirectUrl = Url.Action("MyEquipment", "UsedListings")
            });
        }
        catch
        {
            return StatusCode(500, new
            {
                success = false,
                message = "An error occurred while verifying payment."
            });
        }
    }




    // /// /// /// /// // //

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsSold(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        int? customerId = null;
        int? companyId = null;

        if (User.IsInRole("Customer"))
        {
            var customer = await _context.CustomerProfiles
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (customer == null)
                return NotFound();

            customerId = customer.Id;
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            var company = await _context.Companies
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (company == null)
                return NotFound();

            companyId = company.Id;
        }
        else
        {
            return Forbid();
        }

        var listing = await _context.UsedListings
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                ((customerId != null && x.CustomerId == customerId) ||
                 (companyId != null && x.CompanyId == companyId)) &&
                x.StatusId == 2);

        if (listing == null)
            return NotFound();

        listing.StatusId = 4;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Your item has been marked as sold.";

        return RedirectToAction(nameof(MyEquipment));
    }



    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        int? customerId = null;
        int? companyId = null;

        if (User.IsInRole("Customer"))
        {
            var customer = await _context.CustomerProfiles
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (customer == null)
                return NotFound();

            customerId = customer.Id;
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            var company = await _context.Companies
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (company == null)
                return NotFound();

            companyId = company.Id;
        }
        else
        {
            return Forbid();
        }

        var listing = await _context.UsedListings
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                ((customerId != null && x.CustomerId == customerId) ||
                 (companyId != null && x.CompanyId == companyId)) &&
                x.StatusId == 2);

        if (listing == null)
            return NotFound();

        listing.StatusId = 5;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Your listing has been moved to Deleted Listings.";

        return RedirectToAction(nameof(MyEquipment));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUsedListingViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        int? customerId = null;
        int? companyId = null;

        if (User.IsInRole("Customer"))
        {
            var customer = await _context.CustomerProfiles
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (customer == null)
                return NotFound();

            customerId = customer.Id;
        }
        else if (User.IsInRole("EnergyCompany"))
        {
            var company = await _context.Companies
                .FirstOrDefaultAsync(x => x.UserId == user.Id);

            if (company == null)
                return NotFound();

            companyId = company.Id;
        }
        else
        {
            return Forbid();
        }

        var listing = await _context.UsedListings
            .Include(x => x.Images)
            .FirstOrDefaultAsync(x =>
                x.Id == model.Id &&
                ((customerId != null && x.CustomerId == customerId) ||
                 (companyId != null && x.CompanyId == companyId)) &&
                x.StatusId == 2);

        if (listing == null)
            return NotFound();

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

        const long maxFileSize = 5 * 1024 * 1024;
        const int maxImages = 5;

        var newPhotos = model.Photos?
            .Where(p => p != null && p.Length > 0)
            .ToList() ?? new List<IFormFile>();

        foreach (var photo in newPhotos)
        {
            var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                TempData["ErrorMessage"] =
                    "Only JPG, JPEG, PNG and WEBP images are allowed.";

                return RedirectToAction(nameof(MyEquipment));
            }

            if (photo.Length > maxFileSize)
            {
                TempData["ErrorMessage"] =
                    "Each image must be smaller than 5 MB.";

                return RedirectToAction(nameof(MyEquipment));
            }
        }

        var removedIds = model.RemovedImageIds ?? new List<int>();

        if (removedIds.Distinct().Count() != removedIds.Count ||
            removedIds.Any(id => !listing.Images.Any(img => img.Id == id)))
        {
            TempData["ErrorMessage"] = "Invalid image selection.";
            return RedirectToAction(nameof(MyEquipment));
        }

        var imagesToRemove = listing.Images
            .Where(img => removedIds.Contains(img.Id))
            .ToList();

        var remainingImagesCount =
            listing.Images.Count - imagesToRemove.Count + newPhotos.Count;

        if (remainingImagesCount < 1)
        {
            TempData["ErrorMessage"] =
                "Your listing must have at least one image.";

            return RedirectToAction(nameof(MyEquipment));
        }

        if (remainingImagesCount > maxImages)
        {
            TempData["ErrorMessage"] =
                "You can upload a maximum of 5 images.";

            return RedirectToAction(nameof(MyEquipment));
        }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] =
                "Please check the listing information and try again.";

            return RedirectToAction(nameof(MyEquipment));
        }

        listing.ItemName = model.ItemName;
        listing.Governorate = model.Governorate;
        listing.ContactPhone = model.ContactPhone;
        listing.Price = model.Price;
        listing.ItemConditionId = model.ItemConditionId;
        listing.UsagePeriod = model.UsagePeriod;
        listing.Description = model.Description;
        listing.HasWarranty = model.HasWarranty;

        var oldImagePaths = imagesToRemove
            .Select(x => x.ImagePath)
            .ToList();

        foreach (var image in imagesToRemove)
        {
            _context.UsedListingImages.Remove(image);
        }

        var uploadFolder = Path.Combine(
            _environment.WebRootPath,
            "uploads",
            "used-listings"
        );

        Directory.CreateDirectory(uploadFolder);

        foreach (var photo in newPhotos)
        {
            var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            var fileName = Guid.NewGuid().ToString() + extension;
            var filePath = Path.Combine(uploadFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await photo.CopyToAsync(stream);
            }

            listing.Images.Add(new UsedListingImage
            {
                ImagePath = "/uploads/used-listings/" + fileName
            });
        }

        await _context.SaveChangesAsync();

        foreach (var imagePath in oldImagePaths)
        {
            var fileName = Path.GetFileName(imagePath);

            var physicalPath = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "used-listings",
                fileName
            );

            if (System.IO.File.Exists(physicalPath))
                System.IO.File.Delete(physicalPath);
        }

        TempData["SuccessMessage"] =
            "Your listing has been updated successfully.";

        return RedirectToAction(nameof(MyEquipment));
    }



}
