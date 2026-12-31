using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.orders;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

// Warehouse side of Package 5 orders. The warehouse identity comes
// from the token; another warehouse's order returns 404. Every
// transition writes status history and an in-app notification to
// the pharmacy admin.
public sealed class WarehouseOrderService : IWarehouseOrderService
{
    private readonly ICurrentUserService _currentUser;
    private readonly ICancellableRepository<Order> _orderRepository;
    private readonly ICancellableRepository<OrderItem> _orderItemRepository;
    private readonly ICancellableRepository<OrderStatusHistory> _historyRepository;
    private readonly ICancellableRepository<Warehouse> _warehouseRepository;
    private readonly ICancellableRepository<Notification> _notificationRepository;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public WarehouseOrderService(ICurrentUserService currentUser,
        ICancellableRepository<Order> orderRepository, ICancellableRepository<OrderItem> orderItemRepository,
        ICancellableRepository<OrderStatusHistory> historyRepository, ICancellableRepository<Warehouse> warehouseRepository,
        ICancellableRepository<Notification> notificationRepository, ICancellableUnitOfWork unitOfWork)
    {
        _currentUser = currentUser;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _historyRepository = historyRepository;
        _warehouseRepository = warehouseRepository;
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<PagedResponse<OrderSummaryDto>>> GetOrdersAsync(OrderListQuery query, CancellationToken cancellationToken = default)
    {
        query ??= new OrderListQuery();
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure("Page number must be at least 1 and page size between 1 and 100.", StatusCodes.Status400BadRequest);
        if (query.Status is not null && !Enum.IsDefined(query.Status.Value))
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure("Status is not valid.", StatusCodes.Status400BadRequest);

        var warehouseResult = await LoadWarehouseAsync(cancellationToken);
        if (!warehouseResult.Succeeded)
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure(warehouseResult.Message, warehouseResult.StatusCode, warehouseResult.Errors);

        var warehouse = warehouseResult.Data!;
        var ordersQuery = _orderRepository.Query().Where(order => order.WarehouseId == warehouse.Id);
        if (query.Status is not null)
            ordersQuery = ordersQuery.Where(order => order.Status == query.Status.Value);
        if (query.FromDate is not null)
            ordersQuery = ordersQuery.Where(order => order.PlacedAt >= query.FromDate.Value);
        if (query.ToDate is not null)
            ordersQuery = ordersQuery.Where(order => order.PlacedAt <= query.ToDate.Value);

        var all = await _orderRepository.ToListAsync(
            ordersQuery.OrderByDescending(order => order.PlacedAt).ThenByDescending(order => order.Sequence), cancellationToken);
        var page = all.Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToList();
        await AttachItemsAsync(page, cancellationToken);

        return ServiceResult<PagedResponse<OrderSummaryDto>>.Success(new PagedResponse<OrderSummaryDto>
        {
            Items = page.Select(order => PharmacyOrderService.MapOrder(order, warehouse.Name)).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = all.Count
        }, "Orders retrieved successfully.");
    }

    public async Task<ServiceResult<OrderDetailDto>> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (warehouse, order) = loaded.Data!;
        return ServiceResult<OrderDetailDto>.Success(await BuildDetailAsync(warehouse, order, cancellationToken), "Order retrieved successfully.");
    }

    public async Task<ServiceResult<OrderDetailDto>> AcceptAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (warehouse, order) = loaded.Data!;
        return await TransitionAsync(warehouse, order, () => order.Accept(),
            "Order accepted.", $"Order {order.OrderNumber} was accepted by {warehouse.Name}.", cancellationToken);
    }

    public async Task<ServiceResult<OrderDetailDto>> ModifyQuantityAsync(Guid orderId, ModifyOrderQuantityRequestDto? request, CancellationToken cancellationToken = default)
    {
        if (request?.Items is null || request.Items.Count == 0)
            return ServiceResult<OrderDetailDto>.Failure("At least one item quantity is required.", StatusCodes.Status400BadRequest);
        if (request.Items.Any(item => item.ProposedQuantity < 1))
            return ServiceResult<OrderDetailDto>.Failure("Proposed quantity must be at least 1.", StatusCodes.Status400BadRequest);
        if (request.Items.Select(item => item.OrderItemId).Distinct().Count() != request.Items.Count)
            return ServiceResult<OrderDetailDto>.Failure("Each order item can appear only once.", StatusCodes.Status400BadRequest);

        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (warehouse, order) = loaded.Data!;
        var itemsById = order.Items.ToDictionary(item => item.Id);
        if (request.Items.Any(item => !itemsById.ContainsKey(item.OrderItemId)))
            return ServiceResult<OrderDetailDto>.Failure("One of the items does not belong to this order.", StatusCodes.Status400BadRequest);
        if (request.Items.All(item => itemsById[item.OrderItemId].Quantity == item.ProposedQuantity))
            return ServiceResult<OrderDetailDto>.Failure("Proposed quantities are the same as the ordered quantities.", StatusCodes.Status400BadRequest);

        return await TransitionAsync(warehouse, order, () =>
        {
            foreach (var item in request.Items)
                itemsById[item.OrderItemId].ProposeQuantity(item.ProposedQuantity);
            order.ProposeModification();
        },
            "Quantity modification proposed.", $"A quantity modification was proposed for order {order.OrderNumber}. Review and approve or reject it.", cancellationToken);
    }

    public async Task<ServiceResult<OrderDetailDto>> RejectAsync(Guid orderId, RejectOrderRequestDto? request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request?.Reason))
            return ServiceResult<OrderDetailDto>.Failure("Rejection reason is required.", StatusCodes.Status400BadRequest);

        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (warehouse, order) = loaded.Data!;
        return await TransitionAsync(warehouse, order, () => order.Reject(request.Reason.Trim()),
            "Order rejected.", $"Order {order.OrderNumber} was rejected by {warehouse.Name}. Reason: {request.Reason.Trim()}", cancellationToken);
    }

    public async Task<ServiceResult<OrderDetailDto>> StartProcessingAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (warehouse, order) = loaded.Data!;
        return await TransitionAsync(warehouse, order, () => order.StartProcessing(),
            "Order processing started.", $"Order {order.OrderNumber} is being processed by {warehouse.Name}.", cancellationToken);
    }

    public async Task<ServiceResult<OrderDetailDto>> ShipAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (warehouse, order) = loaded.Data!;
        return await TransitionAsync(warehouse, order, () => order.Ship(),
            "Order shipped.", $"Order {order.OrderNumber} was shipped by {warehouse.Name}. Confirm receipt when it arrives.", cancellationToken);
    }

    private async Task<ServiceResult<OrderDetailDto>> TransitionAsync(Warehouse warehouse, Order order, Action transition,
        string successMessage, string pharmacyNotification, CancellationToken cancellationToken)
    {
        var fromStatus = order.Status;
        try
        {
            transition();
            await _historyRepository.AddAsync(
                new OrderStatusHistory(order.Id, fromStatus, order.Status, warehouse.Id, successMessage), cancellationToken);
            await _notificationRepository.AddAsync(
                Notification.CreateNotification(order.PharmacyId, NotificationType.InApp, pharmacyNotification), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<OrderDetailDto>.Success(await BuildDetailAsync(warehouse, order, cancellationToken), successMessage);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<OrderDetailDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<OrderDetailDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<OrderDetailDto>.Failure(
                "The order could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
        }
    }

    private async Task<ServiceResult<Warehouse>> LoadWarehouseAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid warehouseId || warehouseId == Guid.Empty)
            return ServiceResult<Warehouse>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var warehouse = await _warehouseRepository.GetByIdAsync(warehouseId, cancellationToken);
        if (warehouse is null)
            return ServiceResult<Warehouse>.Failure("Warehouse account was not found.", StatusCodes.Status404NotFound);
        if (!warehouse.IsActive || warehouse.ApprovalStatus != ApprovalState.Approved)
            return ServiceResult<Warehouse>.Failure("Your warehouse must be active and approved to access this resource.", StatusCodes.Status403Forbidden);

        return ServiceResult<Warehouse>.Success(warehouse, string.Empty);
    }

    private async Task<ServiceResult<(Warehouse Warehouse, Order Order)>> LoadOwnOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
            return ServiceResult<(Warehouse, Order)>.Failure("Order was not found.", StatusCodes.Status404NotFound);

        var warehouseResult = await LoadWarehouseAsync(cancellationToken);
        if (!warehouseResult.Succeeded)
            return ServiceResult<(Warehouse, Order)>.Failure(warehouseResult.Message, warehouseResult.StatusCode, warehouseResult.Errors);

        var warehouse = warehouseResult.Data!;
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.WarehouseId != warehouse.Id)
            return ServiceResult<(Warehouse, Order)>.Failure("Order was not found.", StatusCodes.Status404NotFound);

        await AttachItemsAsync([order], cancellationToken);
        return ServiceResult<(Warehouse, Order)>.Success((warehouse, order), string.Empty);
    }

    private async Task<OrderDetailDto> BuildDetailAsync(Warehouse warehouse, Order order, CancellationToken cancellationToken)
    {
        var history = await _historyRepository.ToListAsync(
            _historyRepository.Query().Where(entry => entry.OrderId == order.Id).OrderBy(entry => entry.CreatedAt), cancellationToken);
        var summary = PharmacyOrderService.MapOrder(order, warehouse.Name);

        return new OrderDetailDto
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
        };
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
