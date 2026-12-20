
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pharmacy_Warehouse_Application.services.interfaces;
using Pharmacy_Warehouse_Application.Services.Interfaces;
using pharmacy_warehouse_Domain.Enums.AgentEnum;
using pharmacy_warehouse_Domain.Models;
using pharmacy_warehouse_Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.backgroundservice
{

    public class WhatsAppNotificationWorker
        : BackgroundService
    {
        private static readonly TimeSpan PollingInterval =
            TimeSpan.FromSeconds(10);

        private static readonly TimeSpan ClaimDuration =
            TimeSpan.FromMinutes(2);

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<WhatsAppNotificationWorker>
            _logger;

        public WhatsAppNotificationWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<WhatsAppNotificationWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            using var timer =
                new PeriodicTimer(PollingInterval);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessPendingNotificationsAsync(
                        stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(
                        exception,
                        "Error while processing WhatsApp notifications.");
                }

                try
                {
                    if (!await timer.WaitForNextTickAsync(
                            stoppingToken))
                    {
                        break;
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private async Task ProcessPendingNotificationsAsync(
            CancellationToken cancellationToken)
        {
            using var scope =
                _scopeFactory.CreateScope();

            var db =
                scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

            var whatsappClient =
                scope.ServiceProvider
                    .GetRequiredService<IWhatsAppClient>();

            var now = DateTimeOffset.UtcNow;

            var notifications =
                await db.Notifications
                    .Include(x => x.User)
                    .Where(x =>
                        x.Type == NotificationType.WhatsApp &&
                        x.SentAt == null &&
                        x.NextAttemptAt <= now &&
                        (x.ProcessingUntil == null ||
                         x.ProcessingUntil <= now))
                    .OrderBy(x => x.CreatedAt)
                    .Take(50)
                    .ToListAsync(cancellationToken);

            foreach (var notification in notifications)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!notification.TryClaim(
                        now,
                        ClaimDuration))
                {
                    continue;
                }

                await db.SaveChangesAsync(
                    cancellationToken);

                try
                {
                    if (notification.User is not Warehouse warehouse)
                    {
                        throw new InvalidOperationException(
                            "Notification owner is not a Warehouse.");
                    }

                    await whatsappClient
                        .SendWarehouseDisconnectedAsync(
                            warehouse.WhatsappPhone,
                            notification.Message,
                            cancellationToken);

                    notification.MarkAsSent(
                        DateTimeOffset.UtcNow);

                    await db.SaveChangesAsync(
                        cancellationToken);
                }
                catch (Exception exception)
                {
                    var attempt =
                        notification.AttemptCount + 1;

                    var retryDelay =
                        CalculateRetryDelay(attempt);

                    notification.MarkAsFailed(
                        exception.Message,
                        DateTimeOffset.UtcNow,
                        retryDelay);

                    await db.SaveChangesAsync(
                        cancellationToken);

                    _logger.LogWarning(
                        exception,
                        "WhatsApp notification {NotificationId} failed. Retry after {RetryDelay}.",
                        notification.Id,
                        retryDelay);
                }
            }
        }

        private static TimeSpan CalculateRetryDelay(
            int attempt)
        {
            var seconds =
                Math.Min(
                    3600,
                    Math.Pow(2, Math.Min(attempt, 10)) * 10);

            return TimeSpan.FromSeconds(seconds);
        }
    }
}