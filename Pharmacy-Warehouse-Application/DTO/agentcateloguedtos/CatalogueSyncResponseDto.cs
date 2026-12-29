using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.agentcateloguedtos
{
    public sealed class CatalogueSyncResponseDto
    {
        public Guid SyncLogId { get; init; }
        public Guid WarehouseId { get; init; }
        public SyncStatus Status { get; init; }
        public SyncTrigger Trigger { get; init; }
        public bool IsFullSync { get; init; }

        // True when this idempotency key was already applied and the
        // stored result is returned without re-applying the batch.
        public bool Replayed { get; init; }

        public int ReceivedCount { get; init; }
        public int CreatedCount { get; init; }
        public int UpdatedCount { get; init; }
        public int DeletedCount { get; init; }
        public int SkippedCount { get; init; }
        public int FailedCount { get; init; }


        public string? SourceCursorAfter { get; init; }
        public DateTimeOffset StartedAt { get; init; }
        public DateTimeOffset? CompletedAt { get; init; }
        public DateTimeOffset ServerUtcTime { get; init; }
    }
}
