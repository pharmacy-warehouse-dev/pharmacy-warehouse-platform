namespace Pharmacy_Warehouse_Application.Services.Interfaces;

public interface IAgentHeartbeatMonitorService
{
    Task CheckDisconnectedAgentsAsync(
        CancellationToken cancellationToken = default);
}