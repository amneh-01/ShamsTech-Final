using ShamsTech.Models;

namespace ShamsTech.ViewModels;

public class NotificationsViewModel
{
    public IReadOnlyList<Notification> Items { get; init; } = Array.Empty<Notification>();
    public string Filter { get; init; } = "all";
    public int Page { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public int TotalCount { get; init; }
    public int UnreadCount { get; init; }
}

public sealed record NotificationBadgeViewModel(int UnreadCount);
