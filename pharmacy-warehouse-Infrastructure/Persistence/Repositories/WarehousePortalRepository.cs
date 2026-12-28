
using Microsoft.EntityFrameworkCore;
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
    public sealed class WarehousePortalRepository : IWarehousePortalRepository
    {
        private readonly ApplicationDbContext _db;

        public WarehousePortalRepository(ApplicationDbContext db) => _db = db;

        public async Task<(IReadOnlyList<WarehouseItem> Items, int TotalCount)>
            GetItemsPagedAsync(
                Guid warehouseId,
                WarehouseItemStatus? status,
                string? normalizedSearch,
                string? rawSearch,
                int pageNumber,
                int pageSize,
                CancellationToken cancellationToken = default)
        {
            var query = _db.WarehouseItems
                .AsNoTracking()
                .Where(x => x.WarehouseId == warehouseId);

            if (status.HasValue)
                query = query.Where(x => x.Status == status.Value);

            if (!string.IsNullOrEmpty(normalizedSearch))
            {
                query = query.Where(x =>
                    x.NormalizedNameAr.Contains(normalizedSearch)
                    || x.NormalizedNameEn.Contains(normalizedSearch)
                    || (rawSearch != null && x.Barcode.Contains(rawSearch)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(x => x.NameAr)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public Task<WarehouseItem?> GetItemByIdAsync(
            Guid itemId,
            CancellationToken cancellationToken = default)
            => _db.WarehouseItems
                .SingleOrDefaultAsync(x => x.Id == itemId, cancellationToken);

        public Task<Warehouse?> GetWarehouseByIdAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
            => _db.Warehouses
                .SingleOrDefaultAsync(x => x.Id == warehouseId, cancellationToken);

        public async Task<WarehouseServiceArea?> GetCurrentServiceAreaAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
        {
            var areas = await _db.WarehouseServiceAreas
                .Where(x => x.WarehouseId == warehouseId)
                .OrderByDescending(x => x.IsActive)
                .ThenByDescending(x => x.CreatedAt)
                .ToListAsync(cancellationToken);

            return areas.FirstOrDefault();
        }

        public async Task AddServiceAreaAsync(
            WarehouseServiceArea serviceArea,
            CancellationToken cancellationToken = default)
            => await _db.WarehouseServiceAreas.AddAsync(
                serviceArea, cancellationToken);

        public async Task AddAuditLogAsync(
            AdminAuditLog auditLog,
            CancellationToken cancellationToken = default)
            => await _db.AdminAuditLogs.AddAsync(auditLog, cancellationToken);
    }
}
