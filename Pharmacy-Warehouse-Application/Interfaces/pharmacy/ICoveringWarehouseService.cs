
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy
{
    // A warehouse that can serve one pharmacy right now: approved,
    // active, search-visible, connected, and its approved active
    // service area covers the pharmacy location.
    public sealed class CoveringWarehouse
    {
        public required Warehouse Warehouse { get; init; }
        public required WarehouseConnection Connection { get; init; }
        public WarehousePricing? Pricing { get; init; }

        // Pharmacy location to the service-area centroid, in km.
        // Used only for nearest ordering.
        public double DistanceKm { get; init; }
    }

    // Separate reusable service: which warehouses serve a pharmacy.
    // Search, offers, cart distribution and ordering all need it.
    public interface ICoveringWarehouseService
    {
        Task<IReadOnlyList<CoveringWarehouse>> GetCoveringWarehousesAsync(
            Pharmacy pharmacy,
            CancellationToken cancellationToken = default);
    }
}
