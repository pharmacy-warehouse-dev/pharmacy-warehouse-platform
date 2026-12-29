using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Enums.agentenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{

    /// <summary>
    /// One sync run between a warehouse's Local Agent and the platform.
    /// Up: items/prices/quantities coming from the warehouse system.
    /// Down: a draft invoice injected into the warehouse system
    /// (read/write mode only).
    /// Unique in EF: (WarehouseId, IdempotencyKey), so a retried batch
    /// from the Agent cannot be applied twice.
    /// </summary>
    public sealed class SyncLog
    {
        private SyncLog()
        {
        }

        private SyncLog(
            Guid warehouseId,
            Guid? warehouseConnectionId,
            SyncDirection direction,
            SyncTrigger trigger,
            ConnectionMode mode,
            string idempotencyKey,
            string agentVersion,
            string? schemaMappingVersion,
            string? externalReference,
            string? sourceCursorBefore,
            bool isFullSync,
            Guid? retryOfSyncLogId,
            int attemptNumber)
        {
            if (warehouseId == Guid.Empty)
                throw new ArgumentException("Warehouse id is required.", nameof(warehouseId));

            if (!Enum.IsDefined(direction))
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown sync direction.");

            if (!Enum.IsDefined(trigger))
                throw new ArgumentOutOfRangeException(nameof(trigger), trigger, "Unknown sync trigger.");

            if (direction == SyncDirection.Down && mode != ConnectionMode.ReadWrite)
            {
                throw new InvalidOperationException(
                    "Sync down (draft invoice injection) requires read/write mode.");
            }

            if (attemptNumber < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(attemptNumber),
                    "Attempt number must be at least 1.");

            Id = Guid.NewGuid();
            WarehouseId = warehouseId;
            WarehouseConnectionId = warehouseConnectionId;
            Direction = direction;
            Trigger = trigger;
            Mode = mode;
            IdempotencyKey = ValidateRequired(idempotencyKey, 128, nameof(idempotencyKey));
            AgentVersion = ValidateRequired(agentVersion, 64, nameof(agentVersion));
            SchemaMappingVersion = NormalizeOptional(
                schemaMappingVersion, 64, nameof(schemaMappingVersion));
            ExternalReference = NormalizeOptional(
                externalReference, 128, nameof(externalReference));
            IsFullSync = isFullSync;
            SourceCursorBefore = NormalizeOptional(
                sourceCursorBefore, 512, nameof(sourceCursorBefore));
            RetryOfSyncLogId = retryOfSyncLogId;
            AttemptNumber = attemptNumber;
            Status = SyncStatus.Running;
            StartedAt = DateTimeOffset.UtcNow;
            CreatedAt = DateTime.UtcNow;
        }

        public Guid Id { get; private set; }

        public Guid WarehouseId { get; private set; }

        public Warehouse Warehouse { get; private set; } = null!;

        public Guid? WarehouseConnectionId { get; private set; }

        public WarehouseConnection? WarehouseConnection { get; private set; }

        public SyncDirection Direction { get; private set; }

        public SyncTrigger Trigger { get; private set; }

        // Snapshot of the linking mode during this run.
        public ConnectionMode Mode { get; private set; }

        public SyncStatus Status { get; private set; }

        public string IdempotencyKey { get; private set; } = null!;

        public string AgentVersion { get; private set; } = null!;

        // Version of the AI schema mapping used to read the warehouse DB.
        public string? SchemaMappingVersion { get; private set; }

        // For sync down: the order number / draft invoice reference.
        public string? ExternalReference { get; private set; }

        public Guid? RetryOfSyncLogId { get; private set; }

        public SyncLog? RetryOfSyncLog { get; private set; }

        public int AttemptNumber { get; private set; }

        public int ReceivedCount { get; private set; }

        public int CreatedCount { get; private set; }

        public int UpdatedCount { get; private set; }

        public int DeletedCount { get; private set; }

        public int SkippedCount { get; private set; }

        public int FailedCount { get; private set; }


        // Checkpoint in the warehouse system, so the next incremental
        // sync continues where this one stopped.
        // Catalogue sync only: the batch was the complete catalogue,
        // so missing items were marked DeletedFromSource.
        public bool IsFullSync { get; private set; }

        public string? SourceCursorBefore { get; private set; }

        public string? SourceCursorAfter { get; private set; }

        public string? ErrorMessage { get; private set; }

        public DateTimeOffset StartedAt { get; private set; }

        public DateTimeOffset? CompletedAt { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public int ProcessedCount =>
            CreatedCount + UpdatedCount + DeletedCount + SkippedCount + FailedCount;

        public TimeSpan? Duration =>
            CompletedAt is null ? null : CompletedAt.Value - StartedAt;

        public bool IsFinished => Status != SyncStatus.Running;

        public static SyncLog Start(
            Guid warehouseId,
            SyncDirection direction,
            SyncTrigger trigger,
            ConnectionMode mode,
            string idempotencyKey,
            string agentVersion,
            Guid? warehouseConnectionId = null,
            string? schemaMappingVersion = null,
            string? externalReference = null,
            string? sourceCursorBefore = null,
            bool isFullSync = false)
            => new(
                warehouseId,
                warehouseConnectionId,
                direction,
                trigger,
                mode,
                idempotencyKey,
                agentVersion,
                schemaMappingVersion,
                externalReference,
                sourceCursorBefore,
                isFullSync,
                retryOfSyncLogId: null,
                attemptNumber: 1);

        public void RecordReceived(int count)
        {
            EnsureRunning();

            if (count < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(count),
                    "Received count cannot be negative.");

            ReceivedCount = count;
        }

        public void RecordCreated(int count = 1) => AddCount(count, c => CreatedCount += c);

        public void RecordUpdated(int count = 1) => AddCount(count, c => UpdatedCount += c);

        public void RecordDeleted(int count = 1) => AddCount(count, c => DeletedCount += c);

        public void RecordSkipped(int count = 1) => AddCount(count, c => SkippedCount += c);

        public void RecordFailed(int count = 1) => AddCount(count, c => FailedCount += c);


        public void Complete(string? sourceCursorAfter = null)
        {
            EnsureRunning();

            SourceCursorAfter = NormalizeOptional(
                sourceCursorAfter, 512, nameof(sourceCursorAfter));
            CompletedAt = DateTimeOffset.UtcNow;

            Status = FailedCount == 0
                ? SyncStatus.Succeeded
                : ProcessedCount > FailedCount
                    ? SyncStatus.PartiallySucceeded
                    : SyncStatus.Failed;
        }

        public void Fail(string errorMessage)
        {
            EnsureRunning();

            if (string.IsNullOrWhiteSpace(errorMessage))
                throw new ArgumentException("An error message is required.", nameof(errorMessage));

            var trimmed = errorMessage.Trim();
            ErrorMessage = trimmed.Length > 2000 ? trimmed[..2000] : trimmed;
            CompletedAt = DateTimeOffset.UtcNow;
            Status = SyncStatus.Failed;
        }

        // A retry is a new log row linked to the failed/partial one,
        // with its own idempotency key and the next attempt number.
        public SyncLog CreateRetry(string newIdempotencyKey, string agentVersion)
        {
            if (Status is not (SyncStatus.Failed or SyncStatus.PartiallySucceeded))
            {
                throw new InvalidOperationException(
                    "Only a failed or partially succeeded sync can be retried.");
            }

            return new SyncLog(
                WarehouseId,
                WarehouseConnectionId,
                Direction,
                SyncTrigger.Retry,
                Mode,
                newIdempotencyKey,
                agentVersion,
                SchemaMappingVersion,
                ExternalReference,
                SourceCursorBefore,
                IsFullSync,
                retryOfSyncLogId: Id,
                attemptNumber: AttemptNumber + 1);
        }

        private void AddCount(int count, Action<int> add)
        {
            EnsureRunning();

            if (count <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(count),
                    "Count must be greater than zero.");

            add(count);
        }

        private void EnsureRunning()
        {
            if (Status != SyncStatus.Running)
            {
                throw new InvalidOperationException(
                    "This sync log is already finished and cannot be changed.");
            }
        }

        private static string ValidateRequired(string value, int maxLength, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value is required.", paramName);

            var trimmed = value.Trim();

            if (trimmed.Length > maxLength)
                throw new ArgumentException(
                    $"Value cannot exceed {maxLength} characters.",
                    paramName);

            return trimmed;
        }

        private static string? NormalizeOptional(string? value, int maxLength, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var trimmed = value.Trim();

            if (trimmed.Length > maxLength)
                throw new ArgumentException(
                    $"Value cannot exceed {maxLength} characters.",
                    paramName);

            return trimmed;
        }
    }
}
