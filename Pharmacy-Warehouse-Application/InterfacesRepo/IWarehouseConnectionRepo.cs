using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.Interfaces;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.InterfacesRepo;
public interface IWarehouseConnectionRepo
{
    Task<HeartbeatConnectionData?> GetWarehouseConnectionByWarehouseIdAsync(
        Guid warehouseId,
        CancellationToken cancellationToken = default);
}
