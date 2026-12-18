

using pharmacy_warehouse_Domain.Models;
 
namespace Pharmacy_Warehouse_Application.InterfacesRepo;

public interface IAgentHearthbeatMointerRepo
{
    Task<IReadOnlyList<WarehouseConnection>> GetStaleConnectionsAsync(
        DateTimeOffset cutoff,
        CancellationToken cancellationToken = default);
}