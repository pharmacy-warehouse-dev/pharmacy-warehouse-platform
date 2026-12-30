using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacyOrderCreateTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<IPharmacyCartService> _cartService = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<Order> _orders = [];
    private readonly List<OrderItem> _orderItems = [];
    private readonly List<OrderStatusHistory> _history = [];
    private readonly List<CartItem> _cartItems = [];
    private readonly List<Notification> _notifications = [];
    private readonly Pharmacy _pharmacy = CreatePharmacy();

    [Fact]
    public async Task CreateOrdersAsync_ReadyGroup_CreatesOrderRemovesCartLinesAndNotifies()
    {
        var warehouseId = Guid.NewGuid();
        var cartItem = SeedCartItem();
        SetupCheck(Group(warehouseId, "Warehouse A", meetsMinimum: true, total: 180m, Item(cartItem, isAvailable: true)));
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateOrdersAsync(CashRequest(expectedTotal: 180m));

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        var order = Assert.Single(result.Data!.Orders);
        Assert.Equal(warehouseId, order.WarehouseId);
        Assert.Equal(180m, order.Total);
        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Empty(result.Data.StoppedGroups);
        Assert.Empty(_cartItems);
        Assert.Single(_history);
        var notification = Assert.Single(_notifications);
        Assert.Equal(warehouseId, notification.UserId);
    }

    [Fact]
    public async Task CreateOrdersAsync_BelowMinimumGroup_StopsAloneAndKeepsItsCartLines()
    {
        var readyWarehouseId = Guid.NewGuid();
        var stoppedWarehouseId = Guid.NewGuid();
        var readyCartItem = SeedCartItem();
        var stoppedCartItem = SeedCartItem();
        SetupCheck(
            Group(readyWarehouseId, "Warehouse A", meetsMinimum: true, total: 180m, Item(readyCartItem, isAvailable: true)),
            Group(stoppedWarehouseId, "Warehouse B", meetsMinimum: false, total: 90m, Item(stoppedCartItem, isAvailable: true), amountBelowMinimum: 410m));
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateOrdersAsync(CashRequest());

        Assert.True(result.Succeeded);
        Assert.Single(result.Data!.Orders);
        var stopped = Assert.Single(result.Data.StoppedGroups);
        Assert.Equal(stoppedWarehouseId, stopped.WarehouseId);
        Assert.Equal(410m, stopped.AmountBelowMinimum);
        Assert.Contains("BelowMinimumOrder", stopped.Reasons);
        Assert.Equal(stoppedCartItem.Id, Assert.Single(_cartItems).Id);
    }

    [Fact]
    public async Task CreateOrdersAsync_ExpectedTotalDiffers_Returns409AndCreatesNothing()
    {
        var cartItem = SeedCartItem();
        SetupCheck(Group(Guid.NewGuid(), "Warehouse A", meetsMinimum: true, total: 180m, Item(cartItem, isAvailable: true)));
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateOrdersAsync(CashRequest(expectedTotal: 200m));

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Empty(_orders);
        Assert.Single(_cartItems);
    }

    [Fact]
    public async Task CreateOrdersAsync_BranchEmployee_Returns403()
    {
        var branch = CreateBranch(_pharmacy.Id);
        var employee = new PharmacyEmployee(_pharmacy.Id, branch.Id, "employee@example.com", "01000000004", "Branch", "Employee")
        {
            Id = Guid.NewGuid()
        };
        var sut = CreateSut(new PharmacyAccessContext(employee.Id, MemberRole.BranchEmployee, _pharmacy, employee, branch));

        var result = await sut.CreateOrdersAsync(CashRequest(), branch.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
        Assert.Empty(_orders);
    }

    [Fact]
    public async Task CreateOrdersAsync_EmptyCart_Returns400()
    {
        SetupCheck();
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateOrdersAsync(CashRequest());

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task CreateOrdersAsync_WithoutPaymentTerm_Returns400()
    {
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateOrdersAsync(new CreateOrdersRequestDto());

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    private PharmacyOrderService CreateSut(PharmacyAccessContext access)
    {
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved."));
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new PharmacyOrderService(_pharmacyAccess.Object, _cartService.Object,
            CreateRepository(_orders, order => order.Id), CreateRepository(_orderItems, item => item.Id),
            CreateRepository(_history, entry => entry.Id), CreateRepository(_cartItems, item => item.Id),
            CreateRepository(_notifications, notification => notification.Id),
            CreateRepository(new List<Warehouse>(), warehouse => warehouse.Id), Mock.Of<ICommissionService>(), _unitOfWork.Object);
    }

    private void SetupCheck(params CartWarehouseGroupDto[] groups)
    {
        var check = new CartCheckDto
        {
            Id = Guid.NewGuid(),
            PharmacyId = _pharmacy.Id,
            BranchId = null,
            PaymentTerm = PaymentTerm.Cash,
            IsReady = groups.All(group => group.MeetsMinimum),
            TotalNetAmount = groups.Sum(group => group.TotalNetAmount),
            Warehouses = groups,
            Issues = []
        };
        _cartService.Setup(x => x.CheckAsync(It.IsAny<CartPaymentTermRequestDto>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<CartCheckDto>.Success(check, "Cart checked successfully."));
    }

    private static CartWarehouseGroupDto Group(Guid warehouseId, string name, bool meetsMinimum, decimal total,
        CartCheckedItemDto item, decimal amountBelowMinimum = 0) =>
        new()
        {
            WarehouseId = warehouseId,
            WarehouseName = name,
            MinOrderAmount = meetsMinimum ? 0 : total + amountBelowMinimum,
            TotalNetAmount = total,
            MeetsMinimum = meetsMinimum,
            AmountBelowMinimum = amountBelowMinimum,
            MinimumSuggestion = null,
            Items = [item]
        };

    private static CartCheckedItemDto Item(CartItem cartItem, bool isAvailable) =>
        new()
        {
            Id = cartItem.Id,
            WarehouseItemId = cartItem.WarehouseItemId,
            Barcode = "6221234567890",
            NameAr = "Item name",
            NameEn = "Item",
            Quantity = cartItem.Quantity,
            AvailableQuantity = 100,
            ListPrice = 100m,
            DiscountPercentage = 10m,
            NetUnitPrice = 90m,
            LineNetTotal = 90m * cartItem.Quantity,
            ExpiryDate = null,
            IsAvailable = isAvailable,
            Issues = isAvailable ? [] : ["InsufficientStock"]
        };

    private CartItem SeedCartItem()
    {
        var cartItem = new CartItem(Guid.NewGuid(), Guid.NewGuid(), quantity: 2);
        _cartItems.Add(cartItem);
        return cartItem;
    }

    private static CreateOrdersRequestDto CashRequest(decimal? expectedTotal = null) =>
        new() { PaymentTerm = PaymentTerm.Cash, ExpectedTotal = expectedTotal };

    private PharmacyAccessContext AdminAccess() =>
        new(_pharmacy.Id, MemberRole.PharmacyAdmin, _pharmacy);

    private static Pharmacy CreatePharmacy()
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy", "01000000001", "01000000002",
            "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", 30.05, 31.25)
        {
            Id = Guid.NewGuid()
        };
        pharmacy.Approve(Guid.NewGuid());
        return pharmacy;
    }

    private static PharmacyBranch CreateBranch(Guid parentPharmacyId)
    {
        var branch = new PharmacyBranch(parentPharmacyId, "Branch", "01000000001", "01000000002", "01000000003",
            "Cairo", "Nasr City", "Branch Street", "license.png", 30.05, 31.25);
        branch.Approve(Guid.NewGuid());
        return branch;
    }

    private static ICancellableRepository<T> CreateRepository<T>(List<T> items, Func<T, Guid> id) where T : class
    {
        var repository = new Mock<ICancellableRepository<T>>();
        repository.Setup(x => x.Query()).Returns(() => items.AsQueryable());
        repository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<T>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<T> query, CancellationToken _) => (IReadOnlyList<T>)query.ToList());
        repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<T, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<T, bool>> predicate, CancellationToken _) => items.FirstOrDefault(predicate.Compile()));
        repository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid entityId, CancellationToken _) => items.FirstOrDefault(item => id(item) == entityId));
        repository.Setup(x => x.AddAsync(It.IsAny<T>(), It.IsAny<CancellationToken>()))
            .Callback<T, CancellationToken>((item, _) => items.Add(item))
            .Returns(Task.CompletedTask);
        repository.Setup(x => x.Delete(It.IsAny<T>()))
            .Callback<T>(item => items.Remove(item));
        return repository.Object;
    }
}
