using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShamsTech.Services;
using ShamsTech.ViewModels;

namespace ShamsTech.Controllers;

[Authorize(Roles = "Admin,Customer,EnergyCompany")]
public class NotificationsController : Controller
{
    private const int PageSize = 20;
    private readonly INotificationService _notifications;

    public NotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? filter = "all", int page = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        filter = filter?.ToLowerInvariant() is "read" or "unread" ? filter.ToLowerInvariant() : "all";
        page = Math.Max(1, page);

        var total = await _notifications.CountForUserAsync(userId, filter);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Min(page, totalPages);

        var model = new NotificationsViewModel
        {
            Items = await _notifications.GetForUserAsync(userId, filter, (page - 1) * PageSize, PageSize),
            Filter = filter,
            Page = page,
            TotalPages = totalPages,
            TotalCount = total,
            UnreadCount = await _notifications.GetUnreadCountAsync(userId)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var notification = await _notifications.FindForUserAsync(id, userId);
        if (notification == null)
            return NotFound();

        await _notifications.MarkAsReadAsync(id, userId);
        if (!string.IsNullOrWhiteSpace(notification.ActionUrl) && Url.IsLocalUrl(notification.ActionUrl))
            return LocalRedirect(notification.ActionUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, string filter = "all", int page = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        if (!await _notifications.MarkAsReadAsync(id, userId))
            return NotFound();

        return RedirectToAction(nameof(Index), new { filter, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead(string filter = "all", int page = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        await _notifications.MarkAllAsReadAsync(userId);
        return RedirectToAction(nameof(Index), new { filter, page });
    }
}
