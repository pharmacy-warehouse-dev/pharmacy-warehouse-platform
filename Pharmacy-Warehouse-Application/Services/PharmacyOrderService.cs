using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.orders;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

// Creates one order per warehouse from the current cart. The cart
// check is the final re-check: a warehouse group that is below its
// minimum or has an unavailable line stops alone, its lines stay in
// the cart, and the other groups become orders.
public sealed class PharmacyOrderService : IPharmacyOrderService
{
    private readonly IPharmacyAccessService _pharmacyAccess;
    private readonly IPharmacyCartService _cartService;
    private readonly ICancellableRepository<Order> _orderRepository;
    private readonly ICancellableRepository<OrderItem> _orderItemRepository;
    private readonly ICancellableRepository<OrderStatusHistory> _historyRepository;
    private readonly ICancellableRepository<CartItem> _cartItemRepository;
    private readonly ICancellableRepository<Notification> _notificationRepository;
    private readonly ICancellableRepository<Warehouse> _warehouseRepository;
    private readonly ICommissionService _commissionService;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public PharmacyOrderService(IPharmacyAccessService pharmacyAccess, IPharmacyCartService cartService,
        ICancellableRepository<Order> orderRepository, ICancellableRepository<OrderItem> orderItemRepository,
        ICancellableRepository<OrderStatusHistory> historyRepository, ICancellableRepository<CartItem> cartItemRepository,
        ICancellableRepository<Notification> notificationRepository, ICancellableRepository<Warehouse> warehouseRepository,
        ICommissionService commissionService, ICancellableUnitOfWork unitOfWork)
    {
        _pharmacyAccess = pharmacyAccess;
        _cartService = cartService;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _historyRepository = historyRepository;
        _cartItemRepository = cartItemRepository;
        _notificationRepository = notificationRepository;
        _warehouseRepository = warehouseRepository;
        _commissionService = commissionService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<CreateOrdersResultDto>> CreateOrdersAsync(CreateOrdersRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        if (request?.PaymentTerm is not PaymentTerm paymentTerm || !Enum.IsDefined(paymentTerm))
        {
            var errors = new Dictionary<string, string[]> { ["paymentTerm"] = ["Payment term is required and must be Cash, Credit15, Credit30, Credit45, or Credit60."] };
            return ServiceResult<CreateOrdersResultDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return ServiceResult<CreateOrdersResultDto>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);

        var access = accessResult.Data!;
        if (!access.IsPharmacyAdmin)
            return ServiceResult<CreateOrdersResultDto>.Failure("Only the pharmacy admin can confirm orders.", StatusCodes.Status403Forbidden);

        var checkResult = await _cartService.CheckAsync(new CartPaymentTermRequestDto { PaymentTerm = paymentTerm }, branchId, cancellationToken);
        if (!checkResult.Succeeded)
            return ServiceResult<CreateOrdersResultDto>.Failure(checkResult.Message, checkResult.StatusCode, checkResult.Errors);

        var check = checkResult.Data!;
        if (check.Warehouses.Count == 0)
            return ServiceResult<CreateOrdersResultDto>.Failure("Cart is empty.", StatusCodes.Status400BadRequest);

        var readyGroups = check.Warehouses
            .Where(group => group.MeetsMinimum && group.Items.All(item => item.IsAvailable))
            .ToList();
        var stoppedGroups = check.Warehouses
            .Except(readyGroups)
            .Select(group => new StoppedOrderGroupDto
            {
                WarehouseId = group.WarehouseId,
                WarehouseName = group.WarehouseName,
                AmountBelowMinimum = group.AmountBelowMinimum,
                Reasons = group.Items.SelectMany(item => item.Issues)
                    .Concat(group.MeetsMinimum ? [] : ["BelowMinimumOrder"])
                    .Distinct()
                    .ToList()
            })
            .ToList();

        var liveTotal = readyGroups.Sum(group => group.TotalNetAmount);
        if (request.ExpectedTotal is decimal expectedTotal && expectedTotal != liveTotal)
            return ServiceResult<CreateOrdersResultDto>.Failure(
                $"Prices or quantities changed since the last check. Expected total {expectedTotal:0.00}, live total {liveTotal:0.00}. Check the cart again and re-confirm.",
                StatusCodes.Status409Conflict);

        if (readyGroups.Count == 0)
        {
            return ServiceResult<CreateOrdersResultDto>.Success(
                new CreateOrdersResultDto { Orders = [], StoppedGroups = stoppedGroups },
                "No order was created. Every warehouse group is stopped.");
        }

        try
        {
            var created = new List<(Order Order, CartWarehouseGroupDto Group)>();
            foreach (var group in readyGroups)
            {
                var order = new Order(access.Pharmacy.Id, check.BranchId, group.WarehouseId, paymentTerm, group.MinOrderAmount);
                foreach (var item in group.Items)
                {
                    var orderItem = new OrderItem(order.Id, item.WarehouseItemId, item.Barcode, item.NameAr, item.NameEn,
                        item.Quantity, item.ListPrice, item.DiscountPercentage, item.NetUnitPrice);
                    order.AddItem(orderItem);
                    await _orderItemRepository.AddAsync(orderItem, cancellationToken);
                }

                await _orderRepository.AddAsync(order, cancellationToken);
                await _historyRepository.AddAsync(
                    new OrderStatusHistory(order.Id, null, OrderStatus.New, access.UserId, "Order created from cart."),
                    cancellationToken);
                await _notificationRepository.AddAsync(
                    Notification.CreateNotification(group.WarehouseId, NotificationType.InApp,
                        $"New order from {access.Pharmacy.Name} with total {order.Total:0.00}."),
                    cancellationToken);

                foreach (var item in group.Items)
                {
                    var cartItem = await _cartItemRepository.GetByIdAsync(item.Id, cancellationToken);
                    if (cartItem is not null)
                        _cartItemRepository.Delete(cartItem);
                }

                created.Add((order, group));
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var result = new CreateOrdersResultDto
            {
                Orders = created.Select(x => MapOrder(x.Order, x.Group.WarehouseName)).ToList(),
                StoppedGroups = stoppedGroups
            };
            return ServiceResult<CreateOrdersResultDto>.Success(result, "Orders created successfully.", StatusCodes.Status201Created);
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<CreateOrdersResultDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<CreateOrdersResultDto>.Failure(
                "The cart could not be saved because its data changed. Refresh and try again.",
                StatusCodes.Status409Conflict);
        }
    }

    public async Task<ServiceResult<PagedResponse<OrderSummaryDto>>> GetOrdersAsync(OrderListQuery query, CancellationToken cancellationToken = default)
    {
        query ??= new OrderListQuery();
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure("Page number must be at least 1 and page size between 1 and 100.", StatusCodes.Status400BadRequest);
        if (query.Status is not null && !Enum.IsDefined(query.Status.Value))
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure("Status is not valid.", StatusCodes.Status400BadRequest);

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);

        var access = accessResult.Data!;
        var ordersQuery = _orderRepository.Query().Where(order => order.PharmacyId == access.Pharmacy.Id);
        if (access.IsBranchEmployee)
        {
            if (access.Branch is null)
                return ServiceResult<PagedResponse<OrderSummaryDto>>.Failure("Your branch must be active and approved to access this resource.", StatusCodes.Status403Forbidden);
            ordersQuery = ordersQuery.Where(order => order.BranchId == access.Branch.Id);
        }
        if (query.Status is not null)
            ordersQuery = ordersQuery.Where(order => order.Status == query.Status.Value);
        if (query.WarehouseId is not null)
            ordersQuery = ordersQuery.Where(order => order.WarehouseId == query.WarehouseId.Value);
        if (query.FromDate is not null)
            ordersQuery = ordersQuery.Where(order => order.PlacedAt >= query.FromDate.Value);
        if (query.ToDate is not null)
            ordersQuery = ordersQuery.Where(order => order.PlacedAt <= query.ToDate.Value);

        var all = await _orderRepository.ToListAsync(
            ordersQuery.OrderByDescending(order => order.PlacedAt).ThenByDescending(order => order.Sequence), cancellationToken);
        var page = all.Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToList();

        var warehouseNames = await LoadWarehouseNamesAsync(page.Select(order => order.WarehouseId), cancellationToken);
        var itemsByOrder = await LoadItemsByOrderAsync(page.Select(order => order.Id), cancellationToken);
        foreach (var order in page)
            AttachItems(order, itemsByOrder);

        return ServiceResult<PagedResponse<OrderSummaryDto>>.Success(new PagedResponse<OrderSummaryDto>
        {
            Items = page.Select(order => MapOrder(order, warehouseNames.GetValueOrDefault(order.WarehouseId, string.Empty))).ToList(),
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

        var (access, order) = loaded.Data!;
        return ServiceResult<OrderDetailDto>.Success(await BuildDetailAsync(order, cancellationToken), "Order retrieved successfully.");
    }

    public async Task<ServiceResult<OrderDetailDto>> ApproveModificationAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (access, order) = loaded.Data!;
        if (!access.IsPharmacyAdmin)
            return ServiceResult<OrderDetailDto>.Failure("Only the pharmacy admin can approve a quantity modification.", StatusCodes.Status403Forbidden);

        return await TransitionAsync(access, order, () => order.ApproveModification(),
            "Quantity modification approved.", $"Quantity modification approved for order {order.OrderNumber}.", cancellationToken);
    }

    public async Task<ServiceResult<OrderDetailDto>> RejectModificationAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (access, order) = loaded.Data!;
        if (!access.IsPharmacyAdmin)
            return ServiceResult<OrderDetailDto>.Failure("Only the pharmacy admin can reject a quantity modification.", StatusCodes.Status403Forbidden);

        return await TransitionAsync(access, order, () => order.RejectModification(),
            "Quantity modification rejected.", $"Quantity modification rejected for order {order.OrderNumber}. Accept the original quantities or reject with a reason.", cancellationToken);
    }

    public async Task<ServiceResult<OrderDetailDto>> ConfirmReceiptAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var loaded = await LoadOwnOrderAsync(orderId, cancellationToken);
        if (!loaded.Succeeded)
            return ServiceResult<OrderDetailDto>.Failure(loaded.Message, loaded.StatusCode, loaded.Errors);

        var (access, order) = loaded.Data!;
        var result = await TransitionAsync(access, order, () => order.Complete(),
            "Receipt confirmed.", $"Receipt confirmed for order {order.OrderNumber}.", cancellationToken);
        if (result.Succeeded)
        {
            // Commission record is created at completion, with the
            // warehouse rate in effect now, not lazily on listing.
            await _commissionService.EnsureForCompletedOrderAsync(order.Id, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return result;
    }

    private async Task<ServiceResult<OrderDetailDto>> TransitionAsync(PharmacyAccessContext access, Order order, Action transition,
        string successMessage, string warehouseNotification, CancellationToken cancellationToken)
    {
        var fromStatus = order.Status;
        try
        {
            transition();
            await _historyRepository.AddAsync(
                new OrderStatusHistory(order.Id, fromStatus, order.Status, access.UserId, successMessage), cancellationToken);
            await _notificationRepository.AddAsync(
                Notification.CreateNotification(order.WarehouseId, NotificationType.InApp, warehouseNotification), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<OrderDetailDto>.Success(await BuildDetailAsync(order, cancellationToken), successMessage);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<OrderDetailDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<OrderDetailDto>.Failure(
                "The order could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
        }
    }

    private async Task<ServiceResult<(PharmacyAccessContext Access, Order Order)>> LoadOwnOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        if (orderId == Guid.Empty)
            return ServiceResult<(PharmacyAccessContext, Order)>.Failure("Order was not found.", StatusCodes.Status404NotFound);

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return ServiceResult<(PharmacyAccessContext, Order)>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);

        var access = accessResult.Data!;
        var order = await _orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.PharmacyId != access.Pharmacy.Id
            || (access.IsBranchEmployee && order.BranchId != access.Branch?.Id))
            return ServiceResult<(PharmacyAccessContext, Order)>.Failure("Order was not found.", StatusCodes.Status404NotFound);

        var itemsByOrder = await LoadItemsByOrderAsync([order.Id], cancellationToken);
        AttachItems(order, itemsByOrder);
        return ServiceResult<(PharmacyAccessContext, Order)>.Success((access, order), string.Empty);
    }

    private async Task<OrderDetailDto> BuildDetailAsync(Order order, CancellationToken cancellationToken)
    {
        var warehouseNames = await LoadWarehouseNamesAsync([order.WarehouseId], cancellationToken);
        var history = await _historyRepository.ToListAsync(
            _historyRepository.Query().Where(entry => entry.OrderId == order.Id).OrderBy(entry => entry.CreatedAt), cancellationToken);
        var summary = MapOrder(order, warehouseNames.GetValueOrDefault(order.WarehouseId, string.Empty));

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

    private async Task<Dictionary<Guid, string>> LoadWarehouseNamesAsync(IEnumerable<Guid> warehouseIds, CancellationToken cancellationToken)
    {
        var ids = warehouseIds.Distinct().ToList();
        var warehouses = await _warehouseRepository.ToListAsync(
            _warehouseRepository.Query().Where(warehouse => ids.Contains(warehouse.Id)), cancellationToken);
        return warehouses.ToDictionary(warehouse => warehouse.Id, warehouse => warehouse.Name);
    }

    private async Task<Dictionary<Guid, List<OrderItem>>> LoadItemsByOrderAsync(IEnumerable<Guid> orderIds, CancellationToken cancellationToken)
    {
        var ids = orderIds.Distinct().ToList();
        var items = await _orderItemRepository.ToListAsync(
            _orderItemRepository.Query().Where(item => ids.Contains(item.OrderId)).OrderBy(item => item.CreatedAt), cancellationToken);
        return items.GroupBy(item => item.OrderId).ToDictionary(group => group.Key, group => group.ToList());
    }

    private static void AttachItems(Order order, Dictionary<Guid, List<OrderItem>> itemsByOrder)
    {
        if (order.Items.Count > 0 || !itemsByOrder.TryGetValue(order.Id, out var items))
            return;
        foreach (var item in items)
            order.Items.Add(item);
    }

    internal static OrderSummaryDto MapOrder(Order order, string warehouseName) =>
        new()
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            PharmacyId = order.PharmacyId,
            BranchId = order.BranchId,
            WarehouseId = order.WarehouseId,
            WarehouseName = warehouseName,
            Status = order.Status,
            PaymentTerm = order.PaymentTerm,
            Subtotal = order.Subtotal,
            DiscountTotal = order.DiscountTotal,
            Total = order.Total,
            HasPendingModification = order.HasPendingModification,
            PlacedAt = order.PlacedAt,
            Items = order.Items.Select(item => new OrderItemDto
            {
                Id = item.Id,
                WarehouseItemId = item.WarehouseItemId,
                Barcode = item.BarcodeSnapshot,
                NameAr = item.NameArSnapshot,
                NameEn = item.NameEnSnapshot,
                Quantity = item.Quantity,
                ProposedQuantity = item.ProposedQuantity,
                ListUnitPrice = item.ListUnitPrice,
                DiscountPercentage = item.DiscountPercentage,
                NetUnitPrice = item.NetUnitPrice,
                LineTotal = item.LineTotal
            }).ToList()
        };
}
