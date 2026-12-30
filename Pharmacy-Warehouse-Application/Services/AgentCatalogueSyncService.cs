using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.agentcateloguedtos;
using Pharmacy_Warehouse_Application.Interfaces.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    // Catalogue sync up: the Local Agent pushes the warehouse's items,
    // prices and quantities. Business rules live here; the controller
    // only binds/validates the request and the repository only talks
    // to the database. The whole batch commits in one transaction.
    public sealed class AgentCatalogueSyncService : IAgentCatalogueSyncService
    {
        private readonly IAgentCatalogueRepository _repository;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public AgentCatalogueSyncService(
            IAgentCatalogueRepository repository,
            ICancellableUnitOfWork unitOfWork)
        {
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<CatalogueSyncResponseDto>> SyncAsync(
            ClaimsPrincipal principal,
            CatalogueSyncRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var warehouseIdResult = ResolveWarehouseId(principal);
            if (!warehouseIdResult.Succeeded)
                return ServiceResult<CatalogueSyncResponseDto>.Failure(
                    warehouseIdResult.Message, warehouseIdResult.StatusCode);

            if (request is null || request.Items is null || request.Items.Count == 0)
                return ServiceResult<CatalogueSyncResponseDto>.Failure(
                    "At least one item is required.", 400);

            if (request.Trigger is not (SyncTrigger.Initial
                    or SyncTrigger.IncrementalUpdate or SyncTrigger.Manual))
                return ServiceResult<CatalogueSyncResponseDto>.Failure(
                    "Trigger must be Initial, IncrementalUpdate or Manual for catalogue sync.",
                    400);

            if (request.Items.Any(x => x is null
                    || string.IsNullOrWhiteSpace(x.Barcode)
                    || string.IsNullOrWhiteSpace(x.NameAr)))
                return ServiceResult<CatalogueSyncResponseDto>.Failure(
                    "Every sync item requires a barcode and a name.", 400);

            // The barcode is the item identity inside the warehouse,
            // so one batch cannot carry it twice.
            var duplicateBarcodes = request.Items
                .GroupBy(x => x.Barcode!.Trim(), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToArray();

            if (duplicateBarcodes.Length > 0)
                return ServiceResult<CatalogueSyncResponseDto>.Failure(
                    "Validation failed.", 400,
                    new Dictionary<string, string[]>
                    {
                        ["items"] = duplicateBarcodes
                            .Select(b => $"Barcode '{b}' appears more than once in this batch.")
                            .ToArray()
                    });

            var warehouseId = warehouseIdResult.Data;
            var context = await _repository.GetWarehouseSyncContextAsync(
                warehouseId, cancellationToken);

            var contextFailure = ValidateContext<CatalogueSyncResponseDto>(context);
            if (contextFailure is not null)
                return contextFailure;

            // Idempotent replay: the same key returns the stored
            // result; a still-running batch with the same key conflicts.
            var existing = await _repository.GetSyncLogByIdempotencyKeyAsync(
                warehouseId, request.IdempotencyKey!.Trim(), cancellationToken);

            if (existing is not null)
            {
                if (!existing.IsFinished)
                    return ServiceResult<CatalogueSyncResponseDto>.Failure(
                        "A sync with this idempotency key is still running.", 409);

                return ServiceResult<CatalogueSyncResponseDto>.Success(
                    ToResponse(existing, replayed: true),
                    "Catalogue sync already applied; returning the stored result.");
            }

            try
            {
                return await _unitOfWork.ExecuteInTransactionAsync(
                    ct => ApplyBatchAsync(context!, request, ct),
                    result => result.Succeeded,
                    cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<CatalogueSyncResponseDto>.Failure(
                    "The catalogue changed concurrently. Retry the sync.", 409);
            }
        }

        public async Task<ServiceResult<CatalogueSyncStatusDto>> GetSyncStatusAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken = default)
        {
            var warehouseIdResult = ResolveWarehouseId(principal);
            if (!warehouseIdResult.Succeeded)
                return ServiceResult<CatalogueSyncStatusDto>.Failure(
                    warehouseIdResult.Message, warehouseIdResult.StatusCode);

            var warehouseId = warehouseIdResult.Data;
            var context = await _repository.GetWarehouseSyncContextAsync(
                warehouseId, cancellationToken);

            if (context is null)
                return ServiceResult<CatalogueSyncStatusDto>.Failure(
                    "Warehouse was not found.", 404);

            var lastSync = await _repository.GetLastCatalogueSyncAsync(
                warehouseId, cancellationToken);
            var counts = await _repository.GetItemCountsAsync(
                warehouseId, cancellationToken);

            return ServiceResult<CatalogueSyncStatusDto>.Success(
                new CatalogueSyncStatusDto
                {
                    WarehouseId = warehouseId,
                    WarehouseName = context.WarehouseName,
                    ConnectionId = context.Connection?.Id,
                    Mode = context.Connection?.Mode,
                    ConnectionStatus = context.Connection?.Status,
                    LastHeartbeatAt = context.Connection?.LastHeartbeatAt,
                    LastSyncAt = context.Connection?.LastSyncAt,
                    LastSync = lastSync is null
                        ? null
                        : ToResponse(lastSync, replayed: false),
                    ActiveItemCount = counts.Active,
                    InactiveItemCount = counts.Inactive,
                    DeletedItemCount = counts.Deleted,
                    ServerUtcTime = DateTimeOffset.UtcNow
                },
                "Catalogue sync status retrieved successfully.");
        }
        //5,7,8,3,2,9,6,4,1,20,25,11,15,17
        //1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26,27,28,29,30
        private async Task<ServiceResult<CatalogueSyncResponseDto>> ApplyBatchAsync(
            AgentWarehouseSyncContext context,
            CatalogueSyncRequestDto request,
            CancellationToken cancellationToken)
        {
            var warehouseId = context.WarehouseId;
            var connection = context.Connection!;

            var syncLog = SyncLog.Start(
                warehouseId,
                SyncDirection.Up,
                request.Trigger!.Value,
                connection.Mode,
                request.IdempotencyKey!.Trim(),
                request.AgentVersion!.Trim(),
                warehouseConnectionId: connection.Id,
                schemaMappingVersion: request.SchemaMappingVersion,
                sourceCursorBefore: request.SourceCursorBefore,
                isFullSync: request.IsFullSync);

            syncLog.RecordReceived(request.Items!.Count);
            await _repository.AddSyncLogAsync(syncLog, cancellationToken);

            var existingItems = await _repository.GetWarehouseItemsAsync(
                warehouseId, cancellationToken);
            var itemsByBarcode = existingItems.ToDictionary(
                x => x.Barcode, StringComparer.OrdinalIgnoreCase);

            // Sync touches WarehouseItem only. The platform's own
            // Drug catalogue is unrelated and is never read or
            // written here: barcode exists -> update, else insert.
            var seenBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in request.Items)
            {
                var barcode = item.Barcode!.Trim();
                seenBarcodes.Add(barcode);

                if (itemsByBarcode.TryGetValue(barcode, out var existingItem))
                {
                    existingItem.ApplySyncUpdate(
                        barcode,
                        item.NameAr!,
                        item.QuantityOnHand,
                        item.ListPrice,
                        item.DiscountPercentage,
                        item.IsAvailableInSource ?? true,
                        item.NameEn,
                        item.Description,
                        item.UnitName,
                        item.ExpiryDate,
                        syncLog.Id,
                        item.SourceUpdatedAt);
                    syncLog.RecordUpdated();
                }
                else
                {
                    var created = WarehouseItem.CreateFromSync(
                        warehouseId,
                        barcode,
                        item.NameAr!,
                        item.QuantityOnHand,
                        item.ListPrice,
                        item.DiscountPercentage,
                        item.NameEn,
                        item.Description,
                        item.UnitName,
                        item.ExpiryDate,
                        syncLog.Id,
                        item.SourceUpdatedAt);

                    if (item.IsAvailableInSource == false)
                        created.Deactivate();

                    await _repository.AddWarehouseItemAsync(created, cancellationToken);
                    itemsByBarcode[barcode] = created;
                    syncLog.RecordCreated();
                }
            }

            if (request.IsFullSync)
            {
                foreach (var missing in existingItems.Where(x =>
                             !seenBarcodes.Contains(x.Barcode)
                             && x.Status != WarehouseItemStatus.DeletedFromSource))
                {
                    missing.MarkMissingFromFullSync(syncLog.Id);
                    syncLog.RecordDeleted();
                }
            }

            syncLog.Complete(request.SourceCursorAfter);
            connection.RecordSync(DateTimeOffset.UtcNow);
            connection.UpdateAgentVersion(request.AgentVersion.Trim());

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<CatalogueSyncResponseDto>.Success(
                ToResponse(syncLog, replayed: false),
                "Catalogue synced successfully.");
        }

        private static ServiceResult<Guid> ResolveWarehouseId(ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return ServiceResult<Guid>.Failure("Authentication is required.", 401);

            if (!principal.IsInRole(UserType.Warehouse.ToString()))
                return ServiceResult<Guid>.Failure(
                    "Only a warehouse agent can sync a catalogue.", 403);

            var claim = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(claim, out var warehouseId) || warehouseId == Guid.Empty)
                return ServiceResult<Guid>.Failure(
                    "The authenticated warehouse identity is invalid.", 401);

            return ServiceResult<Guid>.Success(warehouseId, string.Empty);
        }

        private static ServiceResult<T>? ValidateContext<T>(
            AgentWarehouseSyncContext? context)
        {
            if (context is null)
                return ServiceResult<T>.Failure("Warehouse was not found.", 404);

            if (context.ApprovalStatus != ApprovalState.Approved
                || !context.WarehouseIsActive
                || !context.UserIsActive)
                return ServiceResult<T>.Failure(
                    "Warehouse account is not active.", 403);

            if (context.Connection is null)
                return ServiceResult<T>.Failure(
                    "Agent connection is not initialized. Send a heartbeat first.",
                    409);

            return null;
        }

        private static CatalogueSyncResponseDto ToResponse(
            SyncLog syncLog, bool replayed)
            => new()
            {
                SyncLogId = syncLog.Id,
                WarehouseId = syncLog.WarehouseId,
                Status = syncLog.Status,
                Trigger = syncLog.Trigger,
                IsFullSync = syncLog.IsFullSync,
                Replayed = replayed,
                ReceivedCount = syncLog.ReceivedCount,
                CreatedCount = syncLog.CreatedCount,
                UpdatedCount = syncLog.UpdatedCount,
                DeletedCount = syncLog.DeletedCount,
                SkippedCount = syncLog.SkippedCount,
                FailedCount = syncLog.FailedCount,
                SourceCursorAfter = syncLog.SourceCursorAfter,
                StartedAt = syncLog.StartedAt,
                CompletedAt = syncLog.CompletedAt,
                ServerUtcTime = DateTimeOffset.UtcNow
            };
    }
}
