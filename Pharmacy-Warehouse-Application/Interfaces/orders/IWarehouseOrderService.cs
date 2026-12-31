using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.orders;

public interface IWarehouseOrderService
{
    Task<ServiceResult<PagedResponse<OrderSummaryDto>>> GetOrdersAsync(OrderListQuery query, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> AcceptAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> ModifyQuantityAsync(Guid orderId, ModifyOrderQuantityRequestDto? request, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> RejectAsync(Guid orderId, RejectOrderRequestDto? request, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> StartProcessingAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OrderDetailDto>> ShipAsync(Guid orderId, CancellationToken cancellationToken = default);
}
