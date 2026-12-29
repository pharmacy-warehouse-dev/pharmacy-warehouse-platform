using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{

    // Which warehouses can serve a pharmacy right now. Kept separate
    // from search so cart distribution and ordering reuse it.
    // Covering + visible are filtered in the repository query;
    // connected is checked here against the heartbeat state.
    public sealed class CoveringWarehouseService : ICoveringWarehouseService
    {
        private readonly IWarehousePricingRepository _repository;
        private readonly IPharmacySearchRepository _pharmacySearchRepository;

        public CoveringWarehouseService(IPharmacySearchRepository pharmacySearchRepository,
            IWarehousePricingRepository repository)
        {
            _repository = repository;
            _pharmacySearchRepository = pharmacySearchRepository;
        }
        public async Task<IReadOnlyList<CoveringWarehouse>>
            GetCoveringWarehousesAsync(
                Pharmacy pharmacy,
                CancellationToken cancellationToken = default)
        {
            var warehouses = await _pharmacySearchRepository.GetWarehousesCoveringAsync(
                pharmacy.LocationPin, cancellationToken);

            if (warehouses.Count == 0)
                return Array.Empty<CoveringWarehouse>();

            var warehouseIds = warehouses.Select(x => x.Id).ToArray();

            var connections = (await _repository.GetConnectionsAsync(
                    warehouseIds, cancellationToken))
                .ToDictionary(x => x.WarehouseId);

            var pricings = (await _repository.GetPricingsAsync(
                    warehouseIds, cancellationToken))
                .ToDictionary(x => x.WarehouseId);

            var result = new List<CoveringWarehouse>();

            foreach (var warehouse in warehouses)
            {
                // Disconnected warehouse offers are hidden until the
                // agent reconnects.
                if (!connections.TryGetValue(warehouse.Id, out var connection)
                    || connection.Status != ConnectionState.Online)
                    continue;

                var area = warehouse.ServiceAreas.FirstOrDefault(
                    x => x.IsApprovedAndActive()
                        && x.CoversLocation(pharmacy.LocationPin));

                if (area is null)
                    continue;

                result.Add(new CoveringWarehouse
                {
                    Warehouse = warehouse,
                    Connection = connection,
                    Pricing = pricings.GetValueOrDefault(warehouse.Id),
                    DistanceKm = DistanceKm(
                        pharmacy.LocationPin.Y,
                        pharmacy.LocationPin.X,
                        area.Polygon.Centroid.Y,
                        area.Polygon.Centroid.X)
                });
            }

            return result;
        }

        private static double DistanceKm(
            double latitude1, double longitude1,
            double latitude2, double longitude2)
        {
            const double earthRadiusKm = 6371.0;
            var dLat = ToRadians(latitude2 - latitude1);
            var dLon = ToRadians(longitude2 - longitude1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                + Math.Cos(ToRadians(latitude1))
                * Math.Cos(ToRadians(latitude2))
                * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return earthRadiusKm * 2 * Math.Asin(Math.Sqrt(a));
        }

        private static double ToRadians(double degrees)
            => degrees * Math.PI / 180.0;
    }
}
