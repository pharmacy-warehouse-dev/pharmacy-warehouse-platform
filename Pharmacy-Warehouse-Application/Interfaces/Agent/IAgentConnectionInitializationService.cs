using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Agent
{
    public interface IAgentConnectionInitializationService
    {
        Task<WarehouseConnection> InitializeAsync(
            Guid warehouseId,
            ConnectionMode mode,
            string agentVersion,
            CancellationToken cancellationToken = default);
    }
}
