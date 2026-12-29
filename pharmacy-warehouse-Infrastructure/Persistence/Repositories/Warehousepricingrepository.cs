using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public class Warehousepricingrepository : IWarehousePricingRepository
    {
        private readonly ApplicationDbContext _db;
        public Warehousepricingrepository(ApplicationDbContext db) => _db = db;
        public async Task<IReadOnlyList<WarehouseConnection>> GetConnectionsAsync(
              IReadOnlyCollection<Guid> warehouseIds,
              CancellationToken cancellationToken = default)
              => await _db.WarehouseConnections
                  .AsNoTracking()
                  .Where(x => warehouseIds.Contains(x.WarehouseId))
                  .ToListAsync(cancellationToken);

        public async Task<IReadOnlyList<WarehousePricing>> GetPricingsAsync(
            IReadOnlyCollection<Guid> warehouseIds,
            CancellationToken cancellationToken = default)
            => await _db.WarehousePricings
                .AsNoTracking()
                .Where(x => warehouseIds.Contains(x.WarehouseId))
                .ToListAsync(cancellationToken);

        public Task<WarehousePricing?> GetPricingByWarehouseIdAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
            => _db.WarehousePricings
                .SingleOrDefaultAsync(
                    x => x.WarehouseId == warehouseId, cancellationToken);

        public async Task AddPricingAsync(
            WarehousePricing pricing,
            CancellationToken cancellationToken = default)
            => await _db.WarehousePricings.AddAsync(pricing, cancellationToken);




    }
}