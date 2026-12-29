using System.Linq.Expressions;
using Moq;
using NetTopologySuite.Geometries;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacyCartServiceTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<Cart> _carts = [];
    private readonly List<CartItem> _cartItems = [];
    private readonly List<WarehouseItem> _warehouseItems = [];
    private readonly List<Warehouse> _warehouses = [];
    private readonly List<WarehouseServiceArea> _serviceAreas = [];

    [Fact]
    public async Task AddItemAsync_WhenNoCartExists_CreatesPharmacyCartAndReturns201()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 3 });

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        var cart = Assert.Single(_carts);
        Assert.Equal(pharmacy.Id, cart.PharmacyId);
        Assert.Null(cart.BranchId);
        Assert.Equal(PaymentTerm.Cash, cart.PaymentTerm);
        Assert.Equal(cart.Id, result.Data!.Id);
        Assert.Equal(PaymentTerm.Cash, result.Data.PaymentTerm);
        var item = Assert.Single(result.Data.Items);
        Assert.Equal(warehouseItem.Id, item.WarehouseItemId);
        Assert.Equal(warehouseItem.WarehouseId, item.WarehouseId);
        Assert.Equal("Warehouse", item.WarehouseName);
        Assert.Equal(warehouseItem.Barcode, item.Barcode);
        Assert.Equal(warehouseItem.NameAr, item.NameAr);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(warehouseItem.ListPrice, item.ListPrice);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddItemAsync_WhenSameWarehouseItemAddedAgain_IncreasesQuantityAndReturns200()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        var sut = CreateSut(AdminAccess(pharmacy));

        var first = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 2 });
        var second = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 5 });

        Assert.True(first.Succeeded);
        Assert.True(second.Succeeded);
        Assert.Equal(200, second.StatusCode);
        Assert.Single(_carts);
        var item = Assert.Single(second.Data!.Items);
        Assert.Equal(7, item.Quantity);
        Assert.Single(_cartItems);
    }

    [Fact]
    public async Task GetCartAsync_BeforeAnyAdd_ReturnsEmptyShapeWithoutPersistingCart()
    {
        var pharmacy = CreatePharmacy();
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.GetCartAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(200, result.StatusCode);
        Assert.Null(result.Data!.Id);
        Assert.Equal(pharmacy.Id, result.Data.PharmacyId);
        Assert.Null(result.Data.BranchId);
        Assert.Equal(PaymentTerm.Cash, result.Data.PaymentTerm);
        Assert.Empty(result.Data.Items);
        Assert.Empty(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateItemAsync_SetsAbsoluteQuantity()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        var cartItem = SeedCartItem(pharmacy.Id, branchId: null, warehouseItem.Id, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.UpdateItemAsync(cartItem.Id, new UpdateCartItemDto { Quantity = 9 });

        Assert.True(result.Succeeded);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal(9, cartItem.Quantity);
        Assert.Equal(9, Assert.Single(result.Data!.Items).Quantity);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task UpdateItemAsync_WhenQuantityNotPositive_Returns400(int quantity)
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        var cartItem = SeedCartItem(pharmacy.Id, branchId: null, warehouseItem.Id, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.UpdateItemAsync(cartItem.Id, new UpdateCartItemDto { Quantity = quantity });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal(2, cartItem.Quantity);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveItemAsync_RemovesItemAndReturnsUpdatedCart()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        var cartItem = SeedCartItem(pharmacy.Id, branchId: null, warehouseItem.Id, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.RemoveItemAsync(cartItem.Id);

        Assert.True(result.Succeeded);
        Assert.Empty(result.Data!.Items);
        Assert.Empty(_cartItems);
        Assert.Single(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ClearCartAsync_RemovesItemsAndKeepsCart()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        SeedCartItem(pharmacy.Id, branchId: null, warehouseItem.Id, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.ClearCartAsync();

        Assert.True(result.Succeeded);
        var cart = Assert.Single(_carts);
        Assert.Equal(cart.Id, result.Data!.Id);
        Assert.Empty(result.Data.Items);
        Assert.Empty(_cartItems);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateItemAsync_WhenItemBelongsToAnotherBranch_Returns404()
    {
        var pharmacy = CreatePharmacy();
        var ownBranch = CreateBranch(pharmacy.Id);
        var otherBranch = CreateBranch(pharmacy.Id);
        var warehouseItem = SeedWarehouseItem();
        SeedCartItem(pharmacy.Id, ownBranch.Id, warehouseItem.Id, quantity: 1);
        var otherBranchItem = SeedCartItem(pharmacy.Id, otherBranch.Id, warehouseItem.Id, quantity: 2);
        var sut = CreateSut(EmployeeAccess(pharmacy, ownBranch));

        var update = await sut.UpdateItemAsync(otherBranchItem.Id, new UpdateCartItemDto { Quantity = 9 });
        var remove = await sut.RemoveItemAsync(otherBranchItem.Id);

        Assert.False(update.Succeeded);
        Assert.Equal(404, update.StatusCode);
        Assert.False(remove.Succeeded);
        Assert.Equal(404, remove.StatusCode);
        Assert.Equal(2, otherBranchItem.Quantity);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateItemAsync_WhenItemBelongsToAnotherPharmacy_Returns404()
    {
        var pharmacy = CreatePharmacy();
        var otherPharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        SeedCartItem(pharmacy.Id, branchId: null, warehouseItem.Id, quantity: 1);
        var otherPharmacyItem = SeedCartItem(otherPharmacy.Id, branchId: null, warehouseItem.Id, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.UpdateItemAsync(otherPharmacyItem.Id, new UpdateCartItemDto { Quantity = 9 });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
        Assert.Equal(2, otherPharmacyItem.Quantity);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetCartAsync_WhenBranchEmployee_ReturnsOnlyOwnBranchCart()
    {
        var pharmacy = CreatePharmacy();
        var ownBranch = CreateBranch(pharmacy.Id);
        var otherBranch = CreateBranch(pharmacy.Id);
        var warehouseItem = SeedWarehouseItem();
        SeedCartItem(pharmacy.Id, branchId: null, warehouseItem.Id, quantity: 1);
        var ownItem = SeedCartItem(pharmacy.Id, ownBranch.Id, warehouseItem.Id, quantity: 4);
        SeedCartItem(pharmacy.Id, otherBranch.Id, warehouseItem.Id, quantity: 8);
        var sut = CreateSut(EmployeeAccess(pharmacy, ownBranch));

        var result = await sut.GetCartAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(ownBranch.Id, result.Data!.BranchId);
        var item = Assert.Single(result.Data.Items);
        Assert.Equal(ownItem.Id, item.Id);
        Assert.Equal(4, item.Quantity);
    }

    [Fact]
    public async Task AddItemAsync_WhenBranchEmployee_UsesBranchLocationForCoverage()
    {
        var pharmacy = CreatePharmacy(latitude: 31.50, longitude: 32.50);
        var branch = CreateBranch(pharmacy.Id);
        var warehouseItem = SeedWarehouseItem();
        var sut = CreateSut(EmployeeAccess(pharmacy, branch));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 1 });

        Assert.True(result.Succeeded);
        Assert.Equal(branch.Id, result.Data!.BranchId);
        var cart = Assert.Single(_carts);
        Assert.Equal(branch.Id, cart.BranchId);
    }

    [Fact]
    public async Task AddItemAsync_WhenItemInactive_Returns409()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        warehouseItem.Deactivate();
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 1 });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Empty(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenItemExpired_Returns409()
    {
        var pharmacy = CreatePharmacy();
        var yesterday = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        var warehouseItem = SeedWarehouseItem(expiryDate: yesterday);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 1 });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Empty(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenWarehouseDoesNotCoverLocation_Returns404()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem(coversLocation: false);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 1 });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
        Assert.Empty(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenWarehouseNotReceivingOrders_Returns404()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        _warehouses.Single().DisableOrderReceiving();
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 1 });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
        Assert.Empty(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenWarehouseItemMissing_Returns404()
    {
        var pharmacy = CreatePharmacy();
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = Guid.NewGuid(), Quantity = 1 });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
        Assert.Empty(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddItemAsync_WhenQuantityNotPositive_Returns400()
    {
        var pharmacy = CreatePharmacy();
        var warehouseItem = SeedWarehouseItem();
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.AddItemAsync(new AddCartItemDto { WarehouseItemId = warehouseItem.Id, Quantity = 0 });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        Assert.Empty(_carts);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private PharmacyCartService CreateSut(PharmacyAccessContext access)
    {
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved."));
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new PharmacyCartService(_pharmacyAccess.Object, CreateRepository(_carts, cart => cart.Id),
            CreateRepository(_cartItems, item => item.Id), CreateRepository(_warehouseItems, item => item.Id),
            CreateRepository(_warehouses, warehouse => warehouse.Id),
            CreateRepository(_serviceAreas, area => area.Id),
            CreateRepository(new List<PharmacyBranch>(), branch => branch.Id),
            new Mock<ICoveringWarehouseService>().Object, new Mock<IPharmacySearchRepository>().Object,
            _unitOfWork.Object);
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

    private WarehouseItem SeedWarehouseItem(bool coversLocation = true, DateOnly? expiryDate = null)
    {
        var warehouse = new Warehouse("warehouse@example.com", "01000000000", "Warehouse", "Owner",
            "Warehouse", "license.png", "Cairo", "Warehouse Street", "01000000001", "01000000002")
        {
            Id = Guid.NewGuid()
        };
        warehouse.Approve(Guid.NewGuid());
        _warehouses.Add(warehouse);

        var ring = coversLocation
            ? new LinearRing([new Coordinate(31.00, 29.90), new Coordinate(31.50, 29.90), new Coordinate(31.50, 30.20), new Coordinate(31.00, 30.20), new Coordinate(31.00, 29.90)])
            : new LinearRing([new Coordinate(32.00, 31.00), new Coordinate(32.50, 31.00), new Coordinate(32.50, 31.50), new Coordinate(32.00, 31.50), new Coordinate(32.00, 31.00)]);
        var serviceArea = new WarehouseServiceArea(Guid.NewGuid(), warehouse.Id, new Polygon(ring) { SRID = 4326 });
        serviceArea.Approve(warehouse, Guid.NewGuid());
        _serviceAreas.Add(serviceArea);

        var warehouseItem = WarehouseItem.CreateFromSync(warehouse.Id, "6221234567890", "Item name", quantityOnHand: 100,
            listPrice: 50m, discountPercentage: 10m, nameEn: "Item", expiryDate: expiryDate);
        _warehouseItems.Add(warehouseItem);
        return warehouseItem;
    }

    private CartItem SeedCartItem(Guid pharmacyId, Guid? branchId, Guid warehouseItemId, int quantity)
    {
        var cart = new Cart(pharmacyId, branchId);
        var cartItem = new CartItem(cart.Id, warehouseItemId, quantity);
        _carts.Add(cart);
        _cartItems.Add(cartItem);
        return cartItem;
    }

    private static PharmacyAccessContext AdminAccess(Pharmacy pharmacy) =>
        new(pharmacy.Id, MemberRole.PharmacyAdmin, pharmacy);

    private static PharmacyAccessContext EmployeeAccess(Pharmacy pharmacy, PharmacyBranch branch)
    {
        var employee = new PharmacyEmployee(pharmacy.Id, branch.Id, "employee@example.com", "01000000004", "Branch", "Employee")
        {
            Id = Guid.NewGuid()
        };
        return new PharmacyAccessContext(employee.Id, MemberRole.BranchEmployee, pharmacy, employee, branch);
    }

    private static Pharmacy CreatePharmacy(double latitude = 30.05, double longitude = 31.25)
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy", "01000000001", "01000000002",
            "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", latitude, longitude)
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
}
