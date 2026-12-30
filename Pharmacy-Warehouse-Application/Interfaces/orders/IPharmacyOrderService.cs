using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.orders;

public interface IPharmacyOrderService
{
    Task<ServiceResult<CreateOrdersResultDto>> CreateOrdersAsync(CreateOrdersRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<PagedResponse<OrderSummaryDto>>> GetOrdersAsync(OrderListQuery query, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> ApproveModificationAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> RejectModificationAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> ConfirmReceiptAsync(Guid orderId, CancellationToken cancellationToken = default);
}
