
using AidConnect.API.Data;
using AidConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;

        public NotificationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(Notification Notification, bool Created)> CreateNotificationAsync(
            int userId,
            string title,
            string message,
            string notificationType)
        {
            var cutoffTime = DateTime.UtcNow.AddMinutes(-5);

            var existingNotification = await _context.Notifications
                .FirstOrDefaultAsync(n =>
                    n.UserId == userId &&
                    n.Title == title &&
                    n.Message == message &&
                    n.NotificationType == notificationType &&
                    n.CreatedAt >= cutoffTime);

            if (existingNotification != null)
            {
                return (existingNotification, false);
            }

            var notification = new Notification
            {
                UserId = userId,
                Title = title,
                Message = message,
                NotificationType = notificationType,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return (notification, true);
        }
    }
}
