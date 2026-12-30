using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.returnenum;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using pharmacy_warehouse_Infrastructure.Persistence;

namespace pharmacy_warehouse_Infrastructure.Background;

// Notifies platform admins once when a return request passes its
// 48-hour warehouse response deadline still pending, so they can
// follow up with the warehouse. It never approves or rejects the
// return by itself.
public sealed class ReturnOverdueNotificationWorker : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromHours(1);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReturnOverdueNotificationWorker> _logger;

    public ReturnOverdueNotificationWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<ReturnOverdueNotificationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollingInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await NotifyOverdueReturnsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unexpected error while notifying overdue return requests.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                    break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task NotifyOverdueReturnsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var now = DateTime.UtcNow;
        var overdue = await db.Set<ReturnRequest>()
            .Include(request => request.Order)
            .Include(request => request.Warehouse)
            .Where(request => request.Status == ReturnStatus.Pending
                && request.ResponseDueAt < now
                && request.OverdueAdminNotifiedAt == null)
            .ToListAsync(cancellationToken);
        if (overdue.Count == 0)
            return;

        var adminIds = await db.Admins
            .Where(admin => admin.IsActiveUser && admin.ApprovalStatus == ApprovalState.Approved)
            .Select(admin => admin.Id)
            .ToListAsync(cancellationToken);
        if (adminIds.Count == 0)
            return;

        foreach (var request in overdue)
        {
            foreach (var adminId in adminIds)
            {
                db.Set<Notification>().Add(Notification.CreateNotification(
                    adminId, NotificationType.InApp,
                    $"Return request for order {request.Order.OrderNumber} is overdue. " +
                    $"Warehouse {request.Warehouse.Name} did not respond within 48 hours."));
            }
            request.MarkOverdueAdminNotified();
        }

        await db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Notified admins about {Count} overdue return request(s).", overdue.Count);
    }
}
