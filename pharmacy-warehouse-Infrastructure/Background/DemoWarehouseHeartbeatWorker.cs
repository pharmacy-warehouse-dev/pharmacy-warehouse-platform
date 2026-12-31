using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using pharmacy_warehouse_Infrastructure.Persistence;

namespace pharmacy_warehouse_Infrastructure.Background;

// Development-only: keeps the seeded demo warehouse online by
// refreshing its connection heartbeat every minute, since no real
// agent sends heartbeats for it. Registered only in Development
// when SeedData:WarehousePassword is configured.
public sealed class DemoWarehouseHeartbeatWorker : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);
    private const string DemoWarehouseEmail = "warehouse1@example.com";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DemoWarehouseHeartbeatWorker> _logger;

    public DemoWarehouseHeartbeatWorker(IServiceScopeFactory scopeFactory, ILogger<DemoWarehouseHeartbeatWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                var warehouse = await dbContext.Warehouses
                    .FirstOrDefaultAsync(item => item.Email == DemoWarehouseEmail, stoppingToken);
                if (warehouse is not null)
                {
                    var connection = await dbContext.WarehouseConnections
                        .FirstOrDefaultAsync(item => item.WarehouseId == warehouse.Id, stoppingToken);
                    if (connection is not null)
                    {
                        connection.RecordHeartbeat(DateTimeOffset.UtcNow);
                        await dbContext.SaveChangesAsync(stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unexpected error while refreshing the demo warehouse heartbeat.");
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
}
