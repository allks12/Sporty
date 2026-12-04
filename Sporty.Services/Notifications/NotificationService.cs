using Microsoft.EntityFrameworkCore;
using Sporty.Data.Contexts;
using Sporty.Data.Entities;

namespace Sporty.Services.Notifications;

public interface INotificationService {
    Task<List<Notification>> ListByUserAsync(string userId);
    Task<int> GetUnreadCountAsync(string userId);
    Task<bool> MarkAsReadAsync(int notificationId, string userId);
    Task CreateForUsersAsync(IEnumerable<string> userIds, string title, string message);
}

public class NotificationService : INotificationService {
    private readonly SportyDbContext _context;
    private readonly TimeProvider _timeProvider;

    public NotificationService(SportyDbContext context, TimeProvider timeProvider) {
        _context = context;
        _timeProvider = timeProvider;
    }

    public Task<List<Notification>> ListByUserAsync(string userId) => _context.Notifications
        .AsNoTracking()
        .Where(n => n.UserId == userId)
        .OrderByDescending(n => n.CreatedAtUtc)
        .ToListAsync();
    public Task<int> GetUnreadCountAsync(string userId) => _context.Notifications
        .CountAsync(n => n.UserId == userId && !n.IsRead);
    public async Task<bool> MarkAsReadAsync(int notificationId, string userId) {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId);
        if(notification is null) {
            return false;
        }
        notification.IsRead = true;
        await _context.SaveChangesAsync();

        return true;
    }
    public async Task CreateForUsersAsync(IEnumerable<string> userIds, string title, string message) {
        var notifications = userIds
            .Where(userId => !string.IsNullOrWhiteSpace(userId))
            .Distinct()
            .Select(userId => new Notification {
                UserId = userId,
                Title = title,
                Message = message,
                CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
                IsRead = false
            })
            .ToList();

            if(notifications.Count == 0) {return; }

            _context.Notifications.AddRange(notifications);

            await _context.SaveChangesAsync();
    }
}