using pharmacy_warehouse_Domain.Enums.AgentEnum;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services.Interfaces;

public interface IAgentConnectionInitializationService
{
    Task<WarehouseConnection> InitializeAsync(
        Guid warehouseId,
        ConnectionMode mode,
        string agentVersion,
        CancellationToken cancellationToken = default);
}