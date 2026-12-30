using ShamsTech.Models;

namespace ShamsTech.Services;

public sealed record NotificationDraft(
    string Title,
    string Message,
    string Type,
    string Category,
    int? RelatedEntityId = null,
    string? RelatedEntityType = null,
    string? ActionUrl = null,
    string? EventKey = null);

public interface INotificationService
{
    Task<int> CreateForUserAsync(string userId, NotificationDraft draft, CancellationToken cancellationToken = default);
    Task<int> CreateForUsersAsync(IEnumerable<string> userIds, NotificationDraft draft, CancellationToken cancellationToken = default);
    Task<int> CreateForRoleAsync(string role, NotificationDraft draft, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Notification>> GetForUserAsync(string userId, string filter = "all", int skip = 0, int take = 20, CancellationToken cancellationToken = default);
    Task<int> CountForUserAsync(string userId, string filter = "all", CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);
    Task<Notification?> FindForUserAsync(int id, string userId, CancellationToken cancellationToken = default);
    Task<bool> MarkAsReadAsync(int id, string userId, CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default);
}
