using NetTopologySuite.Geometries;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    public interface IPharmacySearchRepository
    {
        Task<Pharmacy?> GetPharmacyByIdAsync(
            Guid pharmacyId,
            CancellationToken cancellationToken = default);

        // Approved, active, search-visible warehouses whose approved
        // active service area covers the point, with their areas.
        Task<IReadOnlyList<Warehouse>> GetWarehousesCoveringAsync(
            Point pharmacyLocation,
            CancellationToken cancellationToken = default);

     

        Task<IReadOnlyList<WarehouseItem>> SearchItemsAsync(
            IReadOnlyCollection<Guid> warehouseIds,
            string? normalizedSearch,
            string? barcode,
            CancellationToken cancellationToken = default);

        Task<WarehouseItem?> GetItemByIdAsync(
            Guid itemId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<WarehouseItem>> GetItemsByBarcodeAsync(
            IReadOnlyCollection<Guid> warehouseIds,
            string barcode,
            CancellationToken cancellationToken = default);
    }
}