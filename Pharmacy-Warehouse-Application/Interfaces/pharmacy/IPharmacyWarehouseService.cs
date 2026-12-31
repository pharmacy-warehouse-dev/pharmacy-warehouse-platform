using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy;

public interface IPharmacyWarehouseService
{
    Task<ServiceResult<IReadOnlyList<PharmacyWarehouseDto>>> GetCoveringWarehousesAsync(CancellationToken cancellationToken = default);
}
