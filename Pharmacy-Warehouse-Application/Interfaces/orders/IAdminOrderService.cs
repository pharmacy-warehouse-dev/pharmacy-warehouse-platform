using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.orders;

public interface IAdminOrderService
{
    Task<ServiceResult<PagedResponse<OrderSummaryDto>>> GetOrdersAsync(OrderListQuery query, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
}
