using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Data;
using ShamsTech.Models;

namespace ShamsTech.Services;

public sealed class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public Task<int> CreateForUserAsync(string userId, NotificationDraft draft, CancellationToken cancellationToken = default) =>
        CreateForUsersAsync(new[] { userId }, draft, cancellationToken);

    public async Task<int> CreateForRoleAsync(string role, NotificationDraft draft, CancellationToken cancellationToken = default)
    {
        var users = await _userManager.GetUsersInRoleAsync(role);
        return await CreateForUsersAsync(users.Select(x => x.Id), draft, cancellationToken);
    }

    public async Task<int> CreateForUsersAsync(IEnumerable<string> userIds, NotificationDraft draft, CancellationToken cancellationToken = default)
    {
        var recipients = userIds
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (recipients.Length == 0)
            return 0;

        var existingRecipients = new HashSet<string>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(draft.EventKey))
        {
            var existing = await _context.Notifications
                .AsNoTracking()
                .Where(x => recipients.Contains(x.UserId) && x.EventKey == draft.EventKey)
                .Select(x => x.UserId)
                .ToListAsync(cancellationToken);
            existingRecipients.UnionWith(existing);
        }

        var now = DateTime.UtcNow;
        var notifications = recipients
            .Where(id => !existingRecipients.Contains(id))
            .Select(id => new Notification
            {
                UserId = id,
                Title = draft.Title,
                Message = draft.Message,
                Type = draft.Type,
                Category = draft.Category,
                RelatedEntityId = draft.RelatedEntityId,
                RelatedEntityType = draft.RelatedEntityType,
                ActionUrl = draft.ActionUrl,
                EventKey = draft.EventKey,
                IsRead = false,
                CreatedAt = now
            })
            .ToList();

        if (notifications.Count == 0)
            return 0;

        _context.Notifications.AddRange(notifications);
        await _context.SaveChangesAsync(cancellationToken);
        return notifications.Count;
    }

    public async Task<IReadOnlyList<Notification>> GetForUserAsync(string userId, string filter = "all", int skip = 0, int take = 20, CancellationToken cancellationToken = default)
    {
        var query = ApplyFilter(_context.Notifications.AsNoTracking().Where(x => x.UserId == userId), filter);
        return await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip(Math.Max(0, skip))
            .Take(Math.Clamp(take, 1, 100))
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountForUserAsync(string userId, string filter = "all", CancellationToken cancellationToken = default) =>
        ApplyFilter(_context.Notifications.AsNoTracking().Where(x => x.UserId == userId), filter)
            .CountAsync(cancellationToken);

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default) =>
        _context.Notifications.AsNoTracking().CountAsync(x => x.UserId == userId && !x.IsRead, cancellationToken);

    public Task<Notification?> FindForUserAsync(int id, string userId, CancellationToken cancellationToken = default) =>
        _context.Notifications.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);

    public async Task<bool> MarkAsReadAsync(int id, string userId, CancellationToken cancellationToken = default)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (notification == null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    public async Task<int> MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default)
    {
        var unread = await _context.Notifications
            .Where(x => x.UserId == userId && !x.IsRead)
            .ToListAsync(cancellationToken);

        if (unread.Count == 0)
            return 0;

        var now = DateTime.UtcNow;
        foreach (var notification in unread)
        {
            notification.IsRead = true;
            notification.ReadAt = now;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return unread.Count;
    }

    private static IQueryable<Notification> ApplyFilter(IQueryable<Notification> query, string? filter) =>
        filter?.ToLowerInvariant() switch
        {
            "unread" => query.Where(x => !x.IsRead),
            "read" => query.Where(x => x.IsRead),
            _ => query
        };
}
