using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    public interface IWarehousePricingRepository
    {
        Task<IReadOnlyList<WarehouseConnection>> GetConnectionsAsync(
     IReadOnlyCollection<Guid> warehouseIds,
     CancellationToken cancellationToken = default);

        Task<IReadOnlyList<WarehousePricing>> GetPricingsAsync(
            IReadOnlyCollection<Guid> warehouseIds,
            CancellationToken cancellationToken = default);

        // Tracked, for pricing upsert.
        Task<WarehousePricing?> GetPricingByWarehouseIdAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        Task AddPricingAsync(
            WarehousePricing pricing,
            CancellationToken cancellationToken = default);
    }
}