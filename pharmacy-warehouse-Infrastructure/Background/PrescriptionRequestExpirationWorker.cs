using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pharmacy_Warehouse_Application.Interfaces.prescription;

namespace pharmacy_warehouse_Infrastructure.Background;

public sealed class PrescriptionRequestExpirationWorker : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(30);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PrescriptionRequestExpirationWorker> _logger;

    public PrescriptionRequestExpirationWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<PrescriptionRequestExpirationWorker> logger)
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
                await ProcessExpiredRequestsAsync(stoppingToken);
                await ProcessImageCleanupJobsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Unexpected error while processing prescription request expiration.");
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

    private async Task ProcessExpiredRequestsAsync(CancellationToken cancellationToken)
    {
        using var discoveryScope = _scopeFactory.CreateScope();
        var expirationService = discoveryScope.ServiceProvider.GetRequiredService<IPrescriptionRequestExpirationService>();
        var requestIds = await expirationService.GetExpiredRequestIdsAsync(cancellationToken);

        foreach (var requestId in requestIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var requestScope = _scopeFactory.CreateScope();
            var requestService = requestScope.ServiceProvider.GetRequiredService<IPrescriptionRequestExpirationService>();
            await requestService.ExpireRequestAsync(requestId, cancellationToken);
        }
    }

    private async Task ProcessImageCleanupJobsAsync(CancellationToken cancellationToken)
    {
        using var discoveryScope = _scopeFactory.CreateScope();
        var expirationService = discoveryScope.ServiceProvider.GetRequiredService<IPrescriptionRequestExpirationService>();
        var jobIds = await expirationService.GetPendingImageCleanupJobIdsAsync(cancellationToken);

        foreach (var jobId in jobIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var jobScope = _scopeFactory.CreateScope();
            var cleanupService = jobScope.ServiceProvider.GetRequiredService<IPrescriptionRequestExpirationService>();
            await cleanupService.ProcessImageCleanupJobAsync(jobId, cancellationToken);
        }
    }
}
