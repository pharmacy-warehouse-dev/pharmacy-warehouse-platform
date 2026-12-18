using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pharmacy_Warehouse_Application.Services.Implementation;
using Pharmacy_Warehouse_Application.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace pharmacy_warehouse_Infrastructure.backgroundservice
{
    public class AgentHeartbeatMonitorWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AgentHeartbeatMonitorWorker> _logger;

        public AgentHeartbeatMonitorWorker(IServiceScopeFactory scopeFactory, ILogger<AgentHeartbeatMonitorWorker> logger)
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
                    var monitor = scope.ServiceProvider.GetRequiredService<IAgentHeartbeatMonitorService>();
                    await monitor.CheckDisconnectedAgentsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Unexpected error while monitoring warehouse agent heartbeats.");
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
}