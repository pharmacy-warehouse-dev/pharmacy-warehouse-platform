using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.agentcateloguedtos
{
    // Everything the catalogue sync service needs about the
    // authenticated warehouse, loaded in one query by the repository.
    // Connection is tracked so the service can record the sync on it;
    // it is null when the agent has never sent a heartbeat.
    public sealed class AgentWarehouseSyncContext
    {
        public Guid WarehouseId { get; init; }
        public string WarehouseName { get; init; } = string.Empty;
        public bool WarehouseIsActive { get; init; }
        public bool UserIsActive { get; init; }
        public ApprovalState ApprovalStatus { get; init; }
        public WarehouseConnection? Connection { get; init; }
    }
}
