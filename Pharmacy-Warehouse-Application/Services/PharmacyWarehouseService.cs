using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class PharmacyWarehouseService : IPharmacyWarehouseService
{
    private readonly IPharmacyAccessService _pharmacyAccessService;
    private readonly ICancellableRepository<Warehouse> _warehouseRepository;
    private readonly ICancellableRepository<WarehouseServiceArea> _serviceAreaRepository;
    private readonly ICancellableRepository<WarehouseConnection> _connectionRepository;

    public PharmacyWarehouseService(IPharmacyAccessService pharmacyAccessService, ICancellableRepository<Warehouse> warehouseRepository,
        ICancellableRepository<WarehouseServiceArea> serviceAreaRepository, ICancellableRepository<WarehouseConnection> connectionRepository)
    {
        _pharmacyAccessService = pharmacyAccessService;
        _warehouseRepository = warehouseRepository;
        _serviceAreaRepository = serviceAreaRepository;
        _connectionRepository = connectionRepository;
    }

    public async Task<ServiceResult<IReadOnlyList<PharmacyWarehouseDto>>> GetCoveringWarehousesAsync(CancellationToken cancellationToken = default)
    {
        var accessResult = await _pharmacyAccessService.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return ServiceResult<IReadOnlyList<PharmacyWarehouseDto>>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);

        var access = accessResult.Data!;
        var location = access.Branch?.LocationPin ?? access.Pharmacy.LocationPin;

        var warehousesQuery = _warehouseRepository.Query()
            .Where(warehouse => warehouse.ApprovalStatus == ApprovalState.Approved && warehouse.IsActiveUser && warehouse.IsActive && warehouse.SearchVisible)
            .OrderBy(warehouse => warehouse.Name);
        var warehouses = await _warehouseRepository.ToListAsync(warehousesQuery, cancellationToken);
        if (warehouses.Count == 0)
            return ServiceResult<IReadOnlyList<PharmacyWarehouseDto>>.Success([], "Covering warehouses retrieved successfully.");

        var warehouseIds = warehouses.Select(warehouse => warehouse.Id).ToList();
        var serviceAreas = await _serviceAreaRepository.ToListAsync(
            _serviceAreaRepository.Query().Where(area => warehouseIds.Contains(area.WarehouseId) && area.IsActive), cancellationToken);
        var connections = await _connectionRepository.ToListAsync(
            _connectionRepository.Query().Where(connection => warehouseIds.Contains(connection.WarehouseId) && connection.Status == ConnectionState.Online), cancellationToken);

        var coveringWarehouseIds = serviceAreas
            .Where(area => area.CoversLocation(location))
            .Select(area => area.WarehouseId)
            .ToHashSet();
        var connectedWarehouseIds = connections.Select(connection => connection.WarehouseId).ToHashSet();

        var result = warehouses
            .Where(warehouse => coveringWarehouseIds.Contains(warehouse.Id) && connectedWarehouseIds.Contains(warehouse.Id))
            .Select(warehouse => new PharmacyWarehouseDto
            {
                Id = warehouse.Id,
                Name = warehouse.Name,
                Governorate = warehouse.Governorate,
                MinOrderAmount = warehouse.MinOrderAmount,
                CanReceiveOrders = warehouse.CanReceiveOrders,
                CreditPurchaseEnabled = warehouse.CreditPurchaseEnabled,
                CreditAvailable = warehouse.CreditPurchaseEnabled && access.Pharmacy.CreditEligible
            })
            .ToList();

        return ServiceResult<IReadOnlyList<PharmacyWarehouseDto>>.Success(result, "Covering warehouses retrieved successfully.");
    }
}
