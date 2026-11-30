using AidConnect.API.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AidConnect.API.Services
{
    public class NotificationBackgroundService : BackgroundService
    {
        private readonly NotificationQueueService _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationBackgroundService> _logger;

        public NotificationBackgroundService(
            NotificationQueueService queue,
            IServiceScopeFactory scopeFactory,
            ILogger<NotificationBackgroundService> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            await foreach (var item in _queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();

                    var notificationService = scope.ServiceProvider
                        .GetRequiredService<NotificationService>();

                    var emailService = scope.ServiceProvider
                        .GetRequiredService<EmailService>();

                    var context = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();

                    // Save notification to database
                    var result = await notificationService.CreateNotificationAsync(
                        item.UserId,
                        item.Title,
                        item.Message,
                        item.NotificationType);

                    // Send email only if a new notification was created
                    if (result.Created)
                    {
                        var user = await context.Users
                            .AsNoTracking()
                            .FirstOrDefaultAsync(
                                u => u.Id == item.UserId,
                                stoppingToken);

                        if (user != null &&
                            !string.IsNullOrWhiteSpace(user.Email))
                        {
                            await emailService.SendEmailAsync(
                                user.Email,
                                item.Title,
                                item.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to process notification for User {UserId}",
                        item.UserId);
                }
            }
        }
    }
}