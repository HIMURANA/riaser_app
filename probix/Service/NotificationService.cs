using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ProBix.Data;
using ProBix.Hubs;
using ProBix.Entity.Notification;

namespace ProBix.Service
{
    /// <summary>
    /// Central place to create a Notification row and push it in real time over
    /// the existing TimeClockHub SignalR connection. Controllers should go through
    /// this instead of writing to the Notifications table directly, so every
    /// notification type stays consistent (persisted + pushed together).
    /// </summary>
    public interface INotificationService
    {
        Task NotifyUserAsync(int userId, ENotificationType type, string title, string message, string? link = null, int? relatedId = null);
        Task NotifyUsersAsync(IEnumerable<int> userIds, ENotificationType type, string title, string message, string? link = null, int? relatedId = null);
        Task NotifyAllActiveUsersAsync(ENotificationType type, string title, string message, string? link = null, int? relatedId = null);
        Task NotifyHrAsync(ENotificationType type, string title, string message, string? link = null, int? relatedId = null);
    }

    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _db;
        private readonly IHubContext<TimeClockHub> _hub;

        public NotificationService(AppDbContext db, IHubContext<TimeClockHub> hub)
        {
            _db = db;
            _hub = hub;
        }

        public async Task NotifyUserAsync(int userId, ENotificationType type, string title, string message, string? link = null, int? relatedId = null)
        {
            await NotifyUsersAsync(new[] { userId }, type, title, message, link, relatedId);
        }

        public async Task NotifyUsersAsync(IEnumerable<int> userIds, ENotificationType type, string title, string message, string? link = null, int? relatedId = null)
        {
            var distinctIds = userIds.Distinct().ToList();
            if (distinctIds.Count == 0) return;

            var notifications = distinctIds.Select(uid => new Notification
            {
                UserId = uid,
                Type = type,
                Title = title,
                Message = message,
                Link = link,
                RelatedId = relatedId,
                IsRead = false
            }).ToList();

            _db.Notifications.AddRange(notifications);
            await _db.SaveChangesAsync();

            foreach (var n in notifications)
            {
                await _hub.Clients.User(n.UserId.ToString()).SendAsync("notification:new", n);
            }
        }

        public async Task NotifyAllActiveUsersAsync(ENotificationType type, string title, string message, string? link = null, int? relatedId = null)
        {
            var activeUserIds = await _db.Users
                .Where(u => u.IsActive != false)
                .Select(u => u.Id)
                .ToListAsync();

            await NotifyUsersAsync(activeUserIds, type, title, message, link, relatedId);
        }

        public async Task NotifyHrAsync(ENotificationType type, string title, string message, string? link = null, int? relatedId = null)
        {
            // HR is identified the same way across the codebase: department_id == 6 (HR) with an access level above 0.
            var hrUserIds = await _db.UserRoles
                .Include(ur => ur.Role)
                .Include(ur => ur.User)
                .Where(ur => ur.Role != null && ur.Role.DepartmentId == 6 && ur.Role.AccessLevel > 0 && ur.User != null && ur.User.IsActive != false)
                .Select(ur => ur.UserId)
                .Distinct()
                .ToListAsync();

            await NotifyUsersAsync(hrUserIds, type, title, message, link, relatedId);
        }
    }
}
