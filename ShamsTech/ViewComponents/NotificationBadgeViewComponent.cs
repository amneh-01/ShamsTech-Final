using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ShamsTech.Services;
using ShamsTech.ViewModels;

namespace ShamsTech.ViewComponents;

public class NotificationBadgeViewComponent : ViewComponent
{
    private readonly INotificationService _notifications;

    public NotificationBadgeViewComponent(INotificationService notifications)
    {
        _notifications = notifications;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (UserClaimsPrincipal.Identity?.IsAuthenticated != true)
            return Content(string.Empty);

        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Content(string.Empty);

        var count = await _notifications.GetUnreadCountAsync(userId);
        return View(new NotificationBadgeViewModel(count));
    }
}
