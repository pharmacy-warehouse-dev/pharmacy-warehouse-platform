using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.orders;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

// Platform-admin view of Package 5 orders: every pharmacy and
// warehouse, read-only.
public sealed class AdminOrderService : IAdminOrderService
{
    private readonly ICancellableRepository<Order> _orderRepository;
    private readonly ICancellableRepository<OrderItem> _orderItemRepository;
    private readonly ICancellableRepository<OrderStatusHistory> _historyRepository;
    private readonly ICancellableRepository<Warehouse> _warehouseRepository;

    public AdminOrderService(
        ICancellableRepository<Order> orderRepository, ICancellableRepository<OrderItem> orderItemRepository,
        ICancellableRepository<OrderStatusHistory> historyRepository, ICancellableRepository<Warehouse> warehouseRepository)
    {
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _historyRepository = historyRepository;
        _warehouseRepository = warehouseRepository;
    }

    public async Task<ServiceResult<PagedResponse<OrderSummaryDto>>> GetOrdersAsync(OrderListQuery query, CancellationToken cancellationToken = default)
    {
        query ??= new OrderListQuery();
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure("Page number must be at least 1 and page size between 1 and 100.", StatusCodes.Status400BadRequest);
        if (query.Status is not null && !Enum.IsDefined(query.Status.Value))
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure("Status is not valid.", StatusCodes.Status400BadRequest);

        var ordersQuery = _orderRepository.Query();
        if (query.Status is not null)
            ordersQuery = ordersQuery.Where(order => order.Status == query.Status.Value);
        if (query.WarehouseId is not null)
            ordersQuery = ordersQuery.Where(order => order.WarehouseId == query.WarehouseId.Value);
        if (query.PharmacyId is not null)
            ordersQuery = ordersQuery.Where(order => order.PharmacyId == query.PharmacyId.Value);
        if (query.FromDate is not null)
            ordersQuery = ordersQuery.Where(order => order.PlacedAt >= query.FromDate.Value);
        if (query.ToDate is not null)
            ordersQuery = ordersQuery.Where(order => order.PlacedAt <= query.ToDate.Value);

        var all = await _orderRepository.ToListAsync(
            ordersQuery.OrderByDescending(order => order.PlacedAt).ThenByDescending(order => order.Sequence), cancellationToken);
        var page = all.Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToList();
        await AttachItemsAsync(page, cancellationToken);
        var warehouseNames = await LoadWarehouseNamesAsync(page.Select(order => order.WarehouseId), cancellationToken);

        return ServiceResult<PagedResponse<OrderSummaryDto>>.Success(new PagedResponse<OrderSummaryDto>
        {
            Items = page.Select(order => PharmacyOrderService.MapOrder(order, warehouseNames.GetValueOrDefault(order.WarehouseId, string.Empty))).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = all.Count
        }, "Orders retrieved successfully.");
    }

    public async Task<ServiceResult<OrderDetailDto>> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        if (orderId == Guid.Empty)
            return ServiceResult<OrderDetailDto>.Failure("Order was not found.", StatusCodes.Status404NotFound);

        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
            return ServiceResult<OrderDetailDto>.Failure("Order was not found.", StatusCodes.Status404NotFound);

        await AttachItemsAsync([order], cancellationToken);
        var warehouseNames = await LoadWarehouseNamesAsync([order.WarehouseId], cancellationToken);
        var history = await _historyRepository.ToListAsync(
            _historyRepository.Query().Where(entry => entry.OrderId == order.Id).OrderBy(entry => entry.CreatedAt), cancellationToken);
        var summary = PharmacyOrderService.MapOrder(order, warehouseNames.GetValueOrDefault(order.WarehouseId, string.Empty));

        return ServiceResult<OrderDetailDto>.Success(new OrderDetailDto
        {
            Id = summary.Id,
            OrderNumber = summary.OrderNumber,
            PharmacyId = summary.PharmacyId,
            BranchId = summary.BranchId,
            WarehouseId = summary.WarehouseId,
            WarehouseName = summary.WarehouseName,
            Status = summary.Status,
            PaymentTerm = summary.PaymentTerm,
            Subtotal = summary.Subtotal,
            DiscountTotal = summary.DiscountTotal,
            Total = summary.Total,
            MinOrderAmountSnapshot = order.MinOrderAmountSnapshot,
            HasPendingModification = summary.HasPendingModification,
            RejectionReason = order.RejectionReason,
            PlacedAt = summary.PlacedAt,
            AcceptedAt = order.AcceptedAt,
            CompletedAt = order.CompletedAt,
            Items = summary.Items,
            History = history.Select(entry => new OrderStatusHistoryDto
            {
                FromStatus = entry.FromStatus,
                ToStatus = entry.ToStatus,
                Note = entry.Note,
                CreatedAt = entry.CreatedAt
            }).ToList()
        }, "Order retrieved successfully.");
    }

    private async Task<Dictionary<Guid, string>> LoadWarehouseNamesAsync(IEnumerable<Guid> warehouseIds, CancellationToken cancellationToken)
    {
        var ids = warehouseIds.Distinct().ToList();
        var warehouses = await _warehouseRepository.ToListAsync(
            _warehouseRepository.Query().Where(warehouse => ids.Contains(warehouse.Id)), cancellationToken);
        return warehouses.ToDictionary(warehouse => warehouse.Id, warehouse => warehouse.Name);
    }

    private async Task AttachItemsAsync(IReadOnlyList<Order> orders, CancellationToken cancellationToken)
    {
        var orderIds = orders.Select(order => order.Id).Distinct().ToList();
        var items = await _orderItemRepository.ToListAsync(
            _orderItemRepository.Query().Where(item => orderIds.Contains(item.OrderId)).OrderBy(item => item.CreatedAt), cancellationToken);
        var itemsByOrder = items.GroupBy(item => item.OrderId).ToDictionary(group => group.Key, group => group.ToList());

        foreach (var order in orders)
        {
            if (order.Items.Count > 0 || !itemsByOrder.TryGetValue(order.Id, out var orderItems))
                continue;
            foreach (var item in orderItems)
                order.Items.Add(item);
        }
    }
}
