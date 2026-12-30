using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;

namespace ShamsTech.Controllers;

[Authorize(Roles = "Supplier")]
public class SupplierController : Controller
{
    private readonly ApplicationDbContext _context;

    public SupplierController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var company = await _context.Companies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId);

        if (company == null)
            return NotFound();

        if (company.StatusId != 2)
            return RedirectToAction("Index", "CompanyAccess");

        var today = DateTime.Today;
        var subscription = await _context.CompanySubscriptions
            .AsNoTracking()
            .Include(x => x.Plan)
            .Include(x => x.Payments)
            .Where(x => x.CompanyId == company.Id)
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync();

        var hasActivePaidSubscription =
            subscription != null &&
            subscription.StatusId == 2 &&
            subscription.StartDate.Date <= today &&
            subscription.EndDate.Date >= today &&
            subscription.Payments.Any(payment => payment.PaymentStatusId == 2);

        if (!hasActivePaidSubscription)
            return RedirectToAction("Index", "CompanyAccess");

        ViewBag.CompanyName = company.CompanyName;
        ViewBag.ActiveSubscription = subscription;
        return View();
    }

    [HttpGet]
    public IActionResult Dashboard() => RedirectToAction(nameof(Index));
}
