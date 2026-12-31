using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacyOrderPhase2Tests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<IPharmacyCartService> _cartService = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<Order> _orders = [];
    private readonly List<OrderItem> _orderItems = [];
    private readonly List<OrderStatusHistory> _history = [];
    private readonly List<CartItem> _cartItems = [];
    private readonly List<Notification> _notifications = [];
    private readonly List<Warehouse> _warehouses = [];
    private readonly Pharmacy _pharmacy = CreatePharmacy();

    [Fact]
    public async Task GetOrdersAsync_AdminSeesAllPharmacyOrders_EmployeeSeesOwnBranchOnly()
    {
        var branch = CreateBranch(_pharmacy.Id);
        SeedOrder(branchId: null);
        SeedOrder(branchId: branch.Id);
        SeedOrder(branchId: Guid.NewGuid());

        var adminResult = await CreateSut(AdminAccess()).GetOrdersAsync(new OrderListQuery());
        var employeeResult = await CreateSut(EmployeeAccess(branch)).GetOrdersAsync(new OrderListQuery());

        Assert.True(adminResult.Succeeded);
        Assert.Equal(3, adminResult.Data!.TotalCount);
        Assert.True(employeeResult.Succeeded);
        Assert.Equal(branch.Id, Assert.Single(employeeResult.Data!.Items).BranchId);
    }

    [Fact]
    public async Task GetOrderAsync_OtherPharmacyOrder_Returns404()
    {
        var order = SeedOrder(branchId: null, pharmacyId: Guid.NewGuid());
        var sut = CreateSut(AdminAccess());

        var result = await sut.GetOrderAsync(order.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task ApproveModificationAsync_Admin_ConfirmsAndRecalculates()
    {
        var order = SeedOrder(branchId: null, quantity: 10);
        order.Items.Single().ProposeQuantity(7);
        order.ProposeModification();
        var sut = CreateSut(AdminAccess());

        var result = await sut.ApproveModificationAsync(order.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatus.Confirmed, result.Data!.Status);
        Assert.Equal(630m, result.Data.Total);
        Assert.Single(_notifications);
    }

    [Fact]
    public async Task RejectModificationAsync_Admin_ReturnsOrderToNew()
    {
        var order = SeedOrder(branchId: null, quantity: 10);
        order.Items.Single().ProposeQuantity(7);
        order.ProposeModification();
        var sut = CreateSut(AdminAccess());

        var result = await sut.RejectModificationAsync(order.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatus.New, result.Data!.Status);
        Assert.Equal(900m, result.Data.Total);
    }

    [Fact]
    public async Task ApproveModificationAsync_Employee_Returns403()
    {
        var branch = CreateBranch(_pharmacy.Id);
        var order = SeedOrder(branchId: branch.Id);
        order.Items.Single().ProposeQuantity(1);
        order.ProposeModification();
        var sut = CreateSut(EmployeeAccess(branch));

        var result = await sut.ApproveModificationAsync(order.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task ConfirmReceiptAsync_EmployeeOwner_CompletesOrder()
    {
        var branch = CreateBranch(_pharmacy.Id);
        var order = SeedOrder(branchId: branch.Id);
        order.Accept();
        order.StartProcessing();
        order.Ship();
        var sut = CreateSut(EmployeeAccess(branch));

        var result = await sut.ConfirmReceiptAsync(order.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatus.Completed, result.Data!.Status);
        Assert.NotNull(result.Data.CompletedAt);
    }

    [Fact]
    public async Task ConfirmReceiptAsync_BeforeShipped_Returns409()
    {
        var order = SeedOrder(branchId: null);
        var sut = CreateSut(AdminAccess());

        var result = await sut.ConfirmReceiptAsync(order.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    private Order SeedOrder(Guid? branchId, Guid? pharmacyId = null, int quantity = 2)
    {
        var warehouse = new Warehouse("warehouse@example.com", "01000000000", "Warehouse", "Owner",
            "Warehouse", "license.png", "Cairo", "Warehouse Street", "01000000001", "01000000002")
        {
            Id = Guid.NewGuid()
        };
        _warehouses.Add(warehouse);

        var order = new Order(pharmacyId ?? _pharmacy.Id, branchId, warehouse.Id, PaymentTerm.Cash, minOrderAmountSnapshot: 0);
        var item = new OrderItem(order.Id, Guid.NewGuid(), "6221234567890", "Item name", "Item",
            quantity, listUnitPrice: 100m, discountPercentage: 10m, netUnitPrice: 90m);
        order.AddItem(item);
        _orders.Add(order);
        _orderItems.Add(item);
        return order;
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
            CreateRepository(_warehouses, warehouse => warehouse.Id), Mock.Of<ICommissionService>(), _unitOfWork.Object);
    }

    private PharmacyAccessContext AdminAccess() =>
        new(_pharmacy.Id, MemberRole.PharmacyAdmin, _pharmacy);

    private PharmacyAccessContext EmployeeAccess(PharmacyBranch branch)
    {
        var employee = new PharmacyEmployee(_pharmacy.Id, branch.Id, "employee@example.com", "01000000004", "Branch", "Employee")
        {
            Id = Guid.NewGuid()
        };
        return new PharmacyAccessContext(employee.Id, MemberRole.BranchEmployee, _pharmacy, employee, branch);
    }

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
