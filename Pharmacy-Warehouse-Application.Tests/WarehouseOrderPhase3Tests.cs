using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class WarehouseOrderPhase3Tests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<Order> _orders = [];
    private readonly List<OrderItem> _orderItems = [];
    private readonly List<OrderStatusHistory> _history = [];
    private readonly List<Warehouse> _warehouses = [];
    private readonly List<Notification> _notifications = [];
    private readonly Warehouse _warehouse = CreateWarehouse();

    [Fact]
    public async Task GetOrdersAsync_ReturnsOnlyOwnWarehouseOrders()
    {
        SeedOrder(_warehouse.Id);
        SeedOrder(Guid.NewGuid());
        var sut = CreateSut();

        var result = await sut.GetOrdersAsync(new OrderListQuery());

        Assert.True(result.Succeeded);
        Assert.Equal(_warehouse.Id, Assert.Single(result.Data!.Items).WarehouseId);
    }

    [Fact]
    public async Task GetOrderAsync_OtherWarehouseOrder_Returns404()
    {
        var order = SeedOrder(Guid.NewGuid());
        var sut = CreateSut();

        var result = await sut.GetOrderAsync(order.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task AcceptAsync_NewOrder_ConfirmsAndNotifiesPharmacy()
    {
        var order = SeedOrder(_warehouse.Id);
        var sut = CreateSut();

        var result = await sut.AcceptAsync(order.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatus.Confirmed, result.Data!.Status);
        Assert.Equal(order.PharmacyId, Assert.Single(_notifications).UserId);
    }

    [Fact]
    public async Task ModifyQuantityAsync_ProposesAndBlocksAccept()
    {
        var order = SeedOrder(_warehouse.Id, quantity: 10);
        var sut = CreateSut();

        var modifyResult = await sut.ModifyQuantityAsync(order.Id, new ModifyOrderQuantityRequestDto
        {
            Items = [new ModifyOrderItemQuantityDto { OrderItemId = order.Items.Single().Id, ProposedQuantity = 7 }]
        });
        var acceptResult = await sut.AcceptAsync(order.Id);

        Assert.True(modifyResult.Succeeded);
        Assert.True(modifyResult.Data!.HasPendingModification);
        Assert.Equal(7, modifyResult.Data.Items.Single().ProposedQuantity);
        Assert.False(acceptResult.Succeeded);
        Assert.Equal(409, acceptResult.StatusCode);
    }

    [Fact]
    public async Task RejectAsync_WithoutReason_Returns400()
    {
        var order = SeedOrder(_warehouse.Id);
        var sut = CreateSut();

        var result = await sut.RejectAsync(order.Id, new RejectOrderRequestDto { Reason = " " });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task FullFlow_AcceptProcessShip_ReachesShipped()
    {
        var order = SeedOrder(_warehouse.Id);
        var sut = CreateSut();

        Assert.True((await sut.AcceptAsync(order.Id)).Succeeded);
        Assert.True((await sut.StartProcessingAsync(order.Id)).Succeeded);
        var shipResult = await sut.ShipAsync(order.Id);

        Assert.True(shipResult.Succeeded);
        Assert.Equal(OrderStatus.Shipped, shipResult.Data!.Status);
        Assert.Equal(3, _history.Count);
    }

    [Fact]
    public async Task ShipAsync_BeforeProcessing_Returns409()
    {
        var order = SeedOrder(_warehouse.Id);
        var sut = CreateSut();

        var result = await sut.ShipAsync(order.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    private Order SeedOrder(Guid warehouseId, int quantity = 2)
    {
        var order = new Order(Guid.NewGuid(), null, warehouseId, PaymentTerm.Cash, minOrderAmountSnapshot: 0);
        var item = new OrderItem(order.Id, Guid.NewGuid(), "6221000000001", "بانادول اكسترا", "Panadol Extra",
            quantity, listUnitPrice: 100m, discountPercentage: 10m, netUnitPrice: 90m);
        order.AddItem(item);
        _orders.Add(order);
        _orderItems.Add(item);
        return order;
    }

    private WarehouseOrderService CreateSut()
    {
        _warehouses.Clear();
        _warehouses.Add(_warehouse);
        _currentUser.SetupGet(x => x.UserId).Returns(_warehouse.Id);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new WarehouseOrderService(_currentUser.Object,
            CreateRepository(_orders, order => order.Id), CreateRepository(_orderItems, item => item.Id),
            CreateRepository(_history, entry => entry.Id), CreateRepository(_warehouses, warehouse => warehouse.Id),
            CreateRepository(_notifications, notification => notification.Id), _unitOfWork.Object);
    }

    private static Warehouse CreateWarehouse()
    {
        var warehouse = Warehouse.CreateWarehouse("warehouse1@example.com", "+201000000051", "Demo", "Warehouse",
            "Nasr City Demo Warehouse", "license.png", "Cairo", "Demo Street", "+201000000061", "+201000000071",
            Guid.NewGuid());
        warehouse.Id = Guid.NewGuid();
        return warehouse;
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
