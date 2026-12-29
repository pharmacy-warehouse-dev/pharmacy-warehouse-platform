using pharmacy_warehouse_Domain.Enums.agentenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.agentcateloguedtos
{
    // Last catalogue sync state for the authenticated warehouse.
    public sealed class CatalogueSyncStatusDto
    {
        public Guid WarehouseId { get; init; }
        public string WarehouseName { get; init; } = string.Empty;

        public Guid? ConnectionId { get; init; }
        public ConnectionMode? Mode { get; init; }
        public ConnectionState? ConnectionStatus { get; init; }
        public DateTimeOffset? LastHeartbeatAt { get; init; }
        public DateTimeOffset? LastSyncAt { get; init; }

        // Null when the warehouse has never synced its catalogue.
        public CatalogueSyncResponseDto? LastSync { get; init; }

        public int ActiveItemCount { get; init; }
        public int InactiveItemCount { get; init; }
        public int DeletedItemCount { get; init; }

        public DateTimeOffset ServerUtcTime { get; init; }
    }
}
