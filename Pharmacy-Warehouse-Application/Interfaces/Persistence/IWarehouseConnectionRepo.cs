using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    public interface IWarehouseConnectionRepo
    {
        Task<HeartbeatConnectionData?> GetWarehouseConnectionByWarehouseIdAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);
        Task<WarehouseResponseDataDto?> GetWarehouseById(Guid warehouseId);

    }
}
