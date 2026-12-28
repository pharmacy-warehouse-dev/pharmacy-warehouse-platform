

using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.agentcateloguedtos;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    // Database access for agent catalogue sync only. No business
    // rules and no SaveChanges here: the service decides, the unit
    // of work commits.
    public sealed class AgentCatalogueRepository : IAgentCatalogueRepository
    {
        private readonly ApplicationDbContext _db;

        public AgentCatalogueRepository(ApplicationDbContext db) => _db = db;

        public async Task<AgentWarehouseSyncContext?> GetWarehouseSyncContextAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
        {
            var context = await _db.Warehouses
                .Where(x => x.Id == warehouseId)
                .Select(x => new AgentWarehouseSyncContext
                {
                    WarehouseId = x.Id,
                    WarehouseName = x.Name,
                    WarehouseIsActive = x.IsActive,
                    UserIsActive = x.IsActiveUser,
                    ApprovalStatus = x.ApprovalStatus
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (context is null)
                return null;

            // Tracked on purpose: the service records the sync and
            // the agent version on the connection.
            var connection = await _db.WarehouseConnections
                .SingleOrDefaultAsync(
                    x => x.WarehouseId == warehouseId, cancellationToken);

            return new AgentWarehouseSyncContext
            {
                WarehouseId = context.WarehouseId,
                WarehouseName = context.WarehouseName,
                WarehouseIsActive = context.WarehouseIsActive,
                UserIsActive = context.UserIsActive,
                ApprovalStatus = context.ApprovalStatus,
                Connection = connection
            };
        }

        public Task<SyncLog?> GetSyncLogByIdempotencyKeyAsync(
            Guid warehouseId,
            string idempotencyKey,
            CancellationToken cancellationToken = default)
            => _db.SyncLogs
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.WarehouseId == warehouseId
                         && x.IdempotencyKey == idempotencyKey,
                    cancellationToken);

        public Task<SyncLog?> GetLastCatalogueSyncAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
            => _db.SyncLogs
                .AsNoTracking()
                .Where(x => x.WarehouseId == warehouseId
                            && x.Direction == SyncDirection.Up)
                .OrderByDescending(x => x.StartedAt)
                .FirstOrDefaultAsync(cancellationToken);

        public async Task<IReadOnlyList<WarehouseItem>> GetWarehouseItemsAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
            => await _db.WarehouseItems
                .Where(x => x.WarehouseId == warehouseId)
                .ToListAsync(cancellationToken);

        public async Task<(int Active, int Inactive, int Deleted)> GetItemCountsAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
        {
            var counts = await _db.WarehouseItems
                .AsNoTracking()
                .Where(x => x.WarehouseId == warehouseId)
                .GroupBy(x => x.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            int Count(WarehouseItemStatus status)
                => counts.FirstOrDefault(x => x.Status == status)?.Count ?? 0;

            return (Count(WarehouseItemStatus.Active),
                    Count(WarehouseItemStatus.Inactive),
                    Count(WarehouseItemStatus.DeletedFromSource));
        }

        public async Task AddSyncLogAsync(
            SyncLog syncLog, CancellationToken cancellationToken = default)
            => await _db.SyncLogs.AddAsync(syncLog, cancellationToken);

        public async Task AddWarehouseItemAsync(
            WarehouseItem item, CancellationToken cancellationToken = default)
            => await _db.WarehouseItems.AddAsync(item, cancellationToken);
    }
}

