using pharmacy_warehouse_Domain.Enums.AgentEnum;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Agent
{
    public sealed class AgentConnectionStatusDto
    {
        public Guid WarehouseId { get; init; }
        public string WarehouseName { get; init; } = string.Empty;
        public Guid ConnectionId { get; init; }
        public ConnectionMode Mode { get; init; }
        public pharmacy_warehouse_Domain.Enums.AgentEnum.ConnectionState Status { get; init; }
        public DateTimeOffset? LastHeartbeatAt { get; init; }
        public string AgentVersion { get; init; } = string.Empty;
        public DateTimeOffset? LastSyncAt { get; init; }
        public DateTimeOffset ServerUtcTime { get; init; }
    }
}
