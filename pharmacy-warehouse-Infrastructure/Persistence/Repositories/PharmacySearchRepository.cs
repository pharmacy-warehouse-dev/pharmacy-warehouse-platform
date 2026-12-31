using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public sealed class PharmacySearchRepository : IPharmacySearchRepository
    {
        private readonly ApplicationDbContext _db;

        public PharmacySearchRepository(ApplicationDbContext db) => _db = db;

        public Task<Pharmacy?> GetPharmacyByIdAsync(
            Guid pharmacyId,
            CancellationToken cancellationToken = default)
            => _db.Pharmacies
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == pharmacyId, cancellationToken);

        public async Task<IReadOnlyList<Warehouse>> GetWarehousesCoveringAsync(
            Point pharmacyLocation,
            CancellationToken cancellationToken = default)
            => await _db.Warehouses
                .AsNoTracking()
                .Include(x => x.ServiceAreas)
                .Where(x => x.ApprovalStatus == ApprovalState.Approved
                    && x.IsActive
                    && x.IsActiveUser
                    && x.SearchVisible
                    && x.ServiceAreas.Any(area =>
                        area.IsActive
                        && area.ReviewedAt != null
                        && area.RejectionReason == null
                        && area.Polygon.Covers(pharmacyLocation)))
                .ToListAsync(cancellationToken);

       

        public async Task<IReadOnlyList<WarehouseItem>> SearchItemsAsync(
            IReadOnlyCollection<Guid> warehouseIds,
            string? normalizedSearch,
            string? barcode,
            CancellationToken cancellationToken = default)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var query = _db.WarehouseItems
                .AsNoTracking()
                .Where(x => warehouseIds.Contains(x.WarehouseId)
                    && x.Status == WarehouseItemStatus.Active
                    && x.QuantityOnHand > 0
                    && (x.ExpiryDate == null || x.ExpiryDate >= today));

            if (!string.IsNullOrEmpty(barcode))
            {
                query = query.Where(x => x.Barcode == barcode);
            }
            else if (!string.IsNullOrEmpty(normalizedSearch))
            {
                query = query.Where(x =>
                    x.NormalizedNameAr.Contains(normalizedSearch)
                    || x.NormalizedNameEn.Contains(normalizedSearch));
            }

            return await query.ToListAsync(cancellationToken);
        }

        public Task<WarehouseItem?> GetItemByIdAsync(
            Guid itemId,
            CancellationToken cancellationToken = default)
            => _db.WarehouseItems
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == itemId, cancellationToken);

        public async Task<IReadOnlyList<WarehouseItem>> GetItemsByBarcodeAsync(
            IReadOnlyCollection<Guid> warehouseIds,
            string barcode,
            CancellationToken cancellationToken = default)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            return await _db.WarehouseItems
                .AsNoTracking()
                .Where(x => warehouseIds.Contains(x.WarehouseId)
                    && x.Barcode == barcode
                    && x.Status == WarehouseItemStatus.Active
                    && x.QuantityOnHand > 0
                    && (x.ExpiryDate == null || x.ExpiryDate >= today))
                .ToListAsync(cancellationToken);
        }
    }
}
