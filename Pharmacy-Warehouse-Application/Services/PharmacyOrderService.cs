using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.orders;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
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
    private readonly ICancellableUnitOfWork _unitOfWork;

    public PharmacyOrderService(IPharmacyAccessService pharmacyAccess, IPharmacyCartService cartService,
        ICancellableRepository<Order> orderRepository, ICancellableRepository<OrderItem> orderItemRepository,
        ICancellableRepository<OrderStatusHistory> historyRepository, ICancellableRepository<CartItem> cartItemRepository,
        ICancellableRepository<Notification> notificationRepository, ICancellableUnitOfWork unitOfWork)
    {
        _pharmacyAccess = pharmacyAccess;
        _cartService = cartService;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _historyRepository = historyRepository;
        _cartItemRepository = cartItemRepository;
        _notificationRepository = notificationRepository;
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
