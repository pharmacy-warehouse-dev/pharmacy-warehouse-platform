using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Agent;
using pharmacy_warehouse_Domain.Enums.AgentEnum;
using pharmacy_warehouse_Domain.Models.pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.services.interfaces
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
