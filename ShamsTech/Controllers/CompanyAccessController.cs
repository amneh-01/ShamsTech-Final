using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;
using ShamsTech.Services;
using System.Security.Claims;
using System.Globalization;

namespace ShamsTech.Controllers;

[Authorize(Roles = "EnergyCompany,Supplier")]
public class CompanyAccessController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly PayPalService _payPalService;
    private readonly IConfiguration _configuration;
    private readonly INotificationService _notifications;
    private readonly ILogger<CompanyAccessController> _logger;

    public CompanyAccessController(
        ApplicationDbContext context,
        PayPalService payPalService,
        IConfiguration configuration,
        INotificationService notifications,
        ILogger<CompanyAccessController> logger)
    {
        _context = context;
        _payPalService = payPalService;
        _configuration = configuration;
        _notifications = notifications;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var company = await _context.Companies
            .AsNoTracking()
            .Include(c => c.Status)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (company == null)
            return NotFound();

        var subscription = await _context.CompanySubscriptions
            .AsNoTracking()
            .Include(s => s.Plan)
            .Include(s => s.Payments)
            .Where(s => s.CompanyId == company.Id)
            .OrderByDescending(s => s.Id)
            .FirstOrDefaultAsync();

        var today = DateTime.Today;

        bool hasActiveSubscription =
            subscription != null &&
            subscription.StatusId == 2 &&
            subscription.StartDate.Date <= today &&
            subscription.EndDate.Date >= today &&
            subscription.Payments.Any(
                p => p.PaymentStatusId == 2);

        // الشركة معتمدة واشتراكها فعّال
        if (company.StatusId == 2 && hasActiveSubscription)
        {
            if (User.IsInRole("EnergyCompany"))
                return RedirectToAction("Index", "EnergyCompany");

            if (User.IsInRole("Supplier"))
                return RedirectToAction("Index", "Supplier");
        }

        var plans = await _context.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.DurationMonths)
            .ToListAsync();

        ViewBag.Company = company;
        ViewBag.Subscription = subscription;
        ViewBag.Plans = plans;
        ViewBag.HasActiveSubscription = hasActiveSubscription;
        ViewBag.PaymentCompleted = hasActiveSubscription;

        ViewBag.AwaitingApproval =
            hasActiveSubscription && company.StatusId == 1;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectPlan(int planId)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (company == null)
            return NotFound();

        if (User.IsInRole("Supplier") && company.StatusId != 2)
            return Forbid();

        if (company.StatusId == 3)
            return Forbid();

        var plan = await _context.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == planId);

        if (plan == null ||
            plan.Price <= 0 ||
            plan.DurationMonths <= 0)
        {
            return BadRequest(new
            {
                message = "Invalid subscription plan."
            });
        }

        // منع دفع اشتراك فعال مرة ثانية
        bool alreadyPaid = await _context.CompanySubscriptions
            .AnyAsync(s =>
                s.CompanyId == company.Id &&
                s.StatusId == 2 &&
                s.EndDate >= DateTime.Today &&
                s.Payments.Any(p => p.PaymentStatusId == 2));

        if (alreadyPaid)
        {
            return BadRequest(new
            {
                message = "You already have a paid subscription."
            });
        }

        if (!decimal.TryParse(
                _configuration["JodToUsdRate"],
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal rate) || rate <= 0)
        {
            return BadRequest(new
            {
                message = "Payment exchange rate is not configured."
            });
        }

        decimal usdAmount = Math.Round(
            plan.Price * rate,
            2,
            MidpointRounding.AwayFromZero);

        if (usdAmount <= 0)
            return BadRequest(new
            {
                message = "Invalid payment amount."
            });

        try
        {
            // إنشاء طلب PayPal
            string orderId = await _payPalService
                .CreatePopupOrderAsync(usdAmount, "USD");

            if (string.IsNullOrWhiteSpace(orderId))
            {
                return StatusCode(502, new
                {
                    message = "Could not create PayPal order."
                });
            }

            var subscription = new CompanySubscription
            {
                CompanyId = company.Id,
                PlanId = plan.Id,
                StartDate = DateTime.Today,
                EndDate = DateTime.Today
                    .AddMonths(plan.DurationMonths),
                StatusId = 1
            };

            var payment = new SubscriptionPayment
            {
                Amount = plan.Price,
                PaymentStatusId = 1,
                PayPalOrderId = orderId
            };

            subscription.Payments.Add(payment);

            _context.CompanySubscriptions.Add(subscription);

            // تخزين الاشتراك والدفع وOrder ID بالداتابيز
            await _context.SaveChangesAsync();

            return Json(new { orderId });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "Could not start PayPal payment. Please try again."
            });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapturePayment(string orderId)
    {
        if (string.IsNullOrWhiteSpace(orderId))
        {
            return BadRequest(new
            {
                message = "Invalid PayPal order."
            });
        }

        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var company = await _context.Companies
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (company == null || company.StatusId == 3)
            return Forbid();

        if (User.IsInRole("Supplier") && company.StatusId != 2)
            return Forbid();

        // البحث عن العملية بالداتابيز وربطها بالشركة
        var subscription = await _context.CompanySubscriptions
            .Include(s => s.Plan)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s =>
                s.CompanyId == company.Id &&
                s.Payments.Any(p => p.PayPalOrderId == orderId));

        if (subscription == null)
        {
            return BadRequest(new
            {
                message = "Payment order not found."
            });
        }

        var payment = subscription.Payments
            .First(p => p.PayPalOrderId == orderId);

        // إذا العملية ناجحة سابقًا، لا نكرر الدفع أو التفعيل
        if (payment.PaymentStatusId == 2)
        {
            return Json(new
            {
                success = true,
                redirectUrl = Url.Action(
                    nameof(Index), "CompanyAccess")
            });
        }

        if (payment.PaymentStatusId != 1 ||
            subscription.StatusId != 1)
        {
            return BadRequest(new
            {
                message = "This payment is no longer pending."
            });
        }

        if (!decimal.TryParse(
                _configuration["JodToUsdRate"],
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal rate) || rate <= 0)
        {
            return BadRequest(new
            {
                message = "Payment exchange rate is not configured."
            });
        }

        decimal expectedAmount = Math.Round(
            payment.Amount * rate,
            2,
            MidpointRounding.AwayFromZero);

        if (expectedAmount <= 0)
            return BadRequest(new { message = "Invalid amount." });

        // التحقق من PayPal
        bool verified = await _payPalService
            .CaptureOrderAndVerifyAsync(
                orderId,
                expectedAmount,
                "USD");

        if (!verified)
        {
            return BadRequest(new
            {
                message = "Payment could not be verified."
            });
        }

        // نجاح الدفع
        payment.PaymentStatusId = 2;
        payment.PaymentDate = DateTime.Now;

        subscription.StatusId = 2;
        subscription.StartDate = DateTime.Today;
        subscription.EndDate = DateTime.Today
            .AddMonths(subscription.Plan.DurationMonths);

        // لا نغيّر Company.StatusId
        await _context.SaveChangesAsync();

        if (User.IsInRole("EnergyCompany"))
        {
            try
            {
                await _notifications.CreateForUserAsync(company.UserId, new NotificationDraft(
                    "Subscription activated", "Your subscription payment was verified and your plan is now active.",
                    "Success", "Subscription", subscription.Id, "CompanySubscription",
                    "/CompanyAccess/Index", $"subscription-payment:{payment.Id}:successful"));
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Could not create subscription payment notification for company {CompanyId}.", company.Id); }
        }

        return Json(new
        {
            success = true,
            redirectUrl = Url.Action(
                nameof(Index), "CompanyAccess")
        });
    }
}
