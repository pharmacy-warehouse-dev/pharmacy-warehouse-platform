using Pharmacy_Warehouse_Application.DTO.Warehouse;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{

    public interface IAgentHeartbeatMonitorRepository
    {
        Task<IReadOnlyList<WarehouseConnection>> GetStaleConnectionsAsync(
            DateTimeOffset cutoff,
            CancellationToken cancellationToken = default);
    }
}
