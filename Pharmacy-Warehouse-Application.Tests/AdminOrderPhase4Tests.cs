using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class AdminOrderPhase4Tests
{
    private readonly List<Order> _orders = [];
    private readonly List<OrderItem> _orderItems = [];
    private readonly List<OrderStatusHistory> _history = [];
    private readonly List<Warehouse> _warehouses = [];

    [Fact]
    public async Task GetOrdersAsync_ReturnsAllOrdersAcrossPharmaciesAndWarehouses()
    {
        SeedOrder(Guid.NewGuid(), Guid.NewGuid());
        SeedOrder(Guid.NewGuid(), Guid.NewGuid());
        var sut = CreateSut();

        var result = await sut.GetOrdersAsync(new OrderListQuery());

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Data!.TotalCount);
    }

    [Fact]
    public async Task GetOrdersAsync_FilterByPharmacy_ReturnsOnlyThatPharmacy()
    {
        var pharmacyId = Guid.NewGuid();
        SeedOrder(pharmacyId, Guid.NewGuid());
        SeedOrder(Guid.NewGuid(), Guid.NewGuid());
        var sut = CreateSut();

        var result = await sut.GetOrdersAsync(new OrderListQuery { PharmacyId = pharmacyId });

        Assert.True(result.Succeeded);
        Assert.Equal(pharmacyId, Assert.Single(result.Data!.Items).PharmacyId);
    }

    [Fact]
    public async Task GetOrdersAsync_FilterByStatus_ReturnsOnlyMatching()
    {
        var accepted = SeedOrder(Guid.NewGuid(), Guid.NewGuid());
        accepted.Accept();
        SeedOrder(Guid.NewGuid(), Guid.NewGuid());
        var sut = CreateSut();

        var result = await sut.GetOrdersAsync(new OrderListQuery { Status = OrderStatus.Confirmed });

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatus.Confirmed, Assert.Single(result.Data!.Items).Status);
    }

    [Fact]
    public async Task GetOrderAsync_MissingOrder_Returns404()
    {
        var sut = CreateSut();

        var result = await sut.GetOrderAsync(Guid.NewGuid());

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    private Order SeedOrder(Guid pharmacyId, Guid warehouseId)
    {
        var warehouse = Warehouse.CreateWarehouse($"warehouse-{warehouseId:N}@example.com", "+201000000051", "Demo", "Warehouse",
            "Demo Warehouse", "license.png", "Cairo", "Demo Street", "+201000000061", "+201000000071", Guid.NewGuid());
        warehouse.Id = warehouseId;
        _warehouses.Add(warehouse);

        var order = new Order(pharmacyId, null, warehouseId, PaymentTerm.Cash, minOrderAmountSnapshot: 0);
        var item = new OrderItem(order.Id, Guid.NewGuid(), "6221000000001", "بانادول اكسترا", "Panadol Extra",
            quantity: 2, listUnitPrice: 100m, discountPercentage: 10m, netUnitPrice: 90m);
        order.AddItem(item);
        _orders.Add(order);
        _orderItems.Add(item);
        return order;
    }

    private AdminOrderService CreateSut() =>
        new(CreateRepository(_orders, order => order.Id), CreateRepository(_orderItems, item => item.Id),
            CreateRepository(_history, entry => entry.Id), CreateRepository(_warehouses, warehouse => warehouse.Id));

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
