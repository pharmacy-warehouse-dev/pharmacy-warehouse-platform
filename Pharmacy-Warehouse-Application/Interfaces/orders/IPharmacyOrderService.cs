using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;

namespace Pharmacy_Warehouse_Application.Interfaces.orders;

public interface IPharmacyOrderService
{
    Task<ServiceResult<CreateOrdersResultDto>> CreateOrdersAsync(CreateOrdersRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default);
}
