using AidConnect.API.Security;

using AidConnect.API.Models;
using AidConnect.API.Services;
using AidConnect.API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AidConnect.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly NotificationQueueService _notificationQueue;

        public NotificationsController(
            ApplicationDbContext context,
            NotificationQueueService notificationQueue)
        {
            _context = context;
            _notificationQueue = notificationQueue;
        }

        // Get all notifications - Admin only
        [HttpGet]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<ActionResult<IEnumerable<Notification>>> GetNotifications()
        {
            return await _context.Notifications
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        // Get notification by ID - Admin only
        [HttpGet("{id}")]
        [Authorize(Roles = AppRoles.SystemAdministrators)]
        public async Task<ActionResult<Notification>> GetNotification(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);

            if (notification == null)
                return NotFound("Notification not found.");

            return notification;
        }

        // Get own notifications
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetUserNotifications(int userId)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Unauthorized();

            if (!User.IsInRole("Admin") && !User.IsInRole(AppRoles.SystemAdministrator) && currentUserId != userId)
                return Forbid();

            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return Ok(notifications);
        }

        // Queue notification - Admin or Emergency Coordinator
        [HttpPost]
        [Authorize(Roles = AppRoles.CrisisManagers)]
        public async Task<IActionResult> CreateNotification(
            Notification notification)
        {
            var user = await _context.Users.FindAsync(notification.UserId);

            if (user == null)
                return BadRequest("Invalid user ID.");

            if (string.IsNullOrWhiteSpace(notification.Title))
                return BadRequest("Notification title is required.");

            if (string.IsNullOrWhiteSpace(notification.Message))
                return BadRequest("Notification message is required.");

            if (string.IsNullOrWhiteSpace(notification.NotificationType))
                return BadRequest("Notification type is required.");

            var queueItem = new NotificationQueueItem
            {
                UserId = notification.UserId,
                Title = notification.Title.Trim(),
                Message = notification.Message.Trim(),
                NotificationType = notification.NotificationType.Trim()
            };

            await _notificationQueue.QueueNotificationAsync(queueItem);

            return Accepted(new
            {
                message = "Notification successfully added to the background queue.",
                userId = queueItem.UserId,
                status = "Queued"
            });
        }

        // Mark own notification as read
        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notification = await _context.Notifications.FindAsync(id);

            if (notification == null)
                return NotFound("Notification not found.");

            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Unauthorized();

            if (!User.IsInRole("Admin") && !User.IsInRole(AppRoles.SystemAdministrator) &&
                notification.UserId != currentUserId)
                return Forbid();

            notification.IsRead = true;

            await _context.SaveChangesAsync();

            return Ok(notification);
        }

        // Mark all own notifications as read
        [HttpPut("user/{userId}/read-all")]
        public async Task<IActionResult> MarkAllAsRead(int userId)
        {
            var currentUserId = GetCurrentUserId();

            if (currentUserId == null)
                return Unauthorized();

            if (!User.IsInRole("Admin") && !User.IsInRole(AppRoles.SystemAdministrator) && currentUserId != userId)
                return Forbid();

            var unreadNotifications = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "All notifications marked as read.",
                updatedCount = unreadNotifications.Count
            });
        }

        // Get current authenticated user's ID from JWT
        private int? GetCurrentUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (int.TryParse(userId, out int id))
                return id;

            return null;
        }
    }
}
