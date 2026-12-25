using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;
using ShamsTech.ViewModels;

namespace ShamsTech.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    { _context = context; _userManager = userManager; }

    public async Task<IActionResult> Dashboard()
    {
        var vm = new AdminDashboardViewModel
        {
            PendingListings = await _context.UsedListings.CountAsync(x => x.StatusId == 1),
            ActiveListings = await _context.UsedListings.CountAsync(x => x.StatusId == 2),
            TotalRevenue = (await _context.ListingPayments.Where(x => x.PaymentStatusId == 2).SumAsync(x => (decimal?)x.Amount) ?? 0m)
                + (await _context.SubscriptionPayments.Where(x => x.PaymentStatusId == 2).SumAsync(x => (decimal?)x.Amount) ?? 0m),
            TotalUsers = await _context.CustomerProfiles.CountAsync(),
            TotalCompanies = await _context.Companies.CountAsync(),
            LatestPendingListings = await _context.UsedListings.AsNoTracking().Include(x => x.Customer).Include(x => x.Company).Where(x => x.StatusId == 1).OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync()
        };
        vm.TotalAccounts = vm.TotalUsers + vm.TotalCompanies;
        return View(vm);
    }

    public async Task<IActionResult> Users()
    {
        var vm = new AdminDashboardViewModel
        {
            Companies = await _context.Companies.AsNoTracking().Include(x => x.User).Include(x => x.Status).OrderByDescending(x => x.Id).ToListAsync(),
            Customers = await _context.CustomerProfiles.AsNoTracking().Include(x => x.User).OrderByDescending(x => x.Id).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Marketplace()
    {
        var vm = new AdminDashboardViewModel { Listings = await _context.UsedListings.AsNoTracking().Include(x => x.Customer).Include(x => x.Company).Include(x => x.Status).Include(x => x.ItemCondition).OrderByDescending(x => x.CreatedAt).ToListAsync() };
        return View(vm);
    }

    public async Task<IActionResult> Requests()
    {
        var vm = new AdminDashboardViewModel { Requests = await _context.ServiceRequests.AsNoTracking().Include(x => x.Customer).Include(x => x.RequestType).Include(x => x.Status).OrderByDescending(x => x.CreatedAt).ToListAsync() };
        return View(vm);
    }

    public async Task<IActionResult> FinancialReports()
    {
        var vm = new AdminDashboardViewModel
        {
            ListingPayments = await _context.ListingPayments.AsNoTracking().Include(x => x.Listing).ThenInclude(x => x.Customer).Include(x => x.PaymentStatus).OrderByDescending(x => x.PaymentDate).ToListAsync(),
            SubscriptionPayments = await _context.SubscriptionPayments.AsNoTracking().Include(x => x.Subscription).ThenInclude(x => x.Plan).Include(x => x.PaymentStatus).OrderByDescending(x => x.PaymentDate).ToListAsync()
        };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCompanyStatus(int id, int statusId)
    {
        if (statusId is < 1 or > 3) return BadRequest();
        var company = await _context.Companies.FindAsync(id);
        if (company == null) return NotFound();
        company.StatusId = statusId;
        if (statusId == 2) { company.ApprovedAt = DateTime.UtcNow; company.ApprovedBy = _userManager.GetUserId(User); }
        else { company.ApprovedAt = null; company.ApprovedBy = null; }
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserAccess(string userId, bool blocked)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return NotFound();
        user.LockoutEnabled = true;
        user.LockoutEnd = blocked ? DateTimeOffset.UtcNow.AddYears(100) : null;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            TempData["AdminError"] = string.Join(" ", result.Errors.Select(e => e.Description));
        }
        return RedirectToAction(nameof(Users));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateListingStatus(int id, int statusId)
    {
        if (statusId is < 1 or > 5) return BadRequest();
        var listing = await _context.UsedListings.FindAsync(id);
        if (listing == null) return NotFound();
        listing.StatusId = statusId;
        await _context.SaveChangesAsync();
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

}
