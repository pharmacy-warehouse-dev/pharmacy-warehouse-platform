using System.Linq.Expressions;
using Moq;
using NetTopologySuite.Geometries;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacyCartDistributeCheckTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<ICoveringWarehouseService> _coveringWarehouses = new();
    private readonly Mock<IPharmacySearchRepository> _searchRepository = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<Cart> _carts = [];
    private readonly List<CartItem> _cartItems = [];
    private readonly List<WarehouseItem> _warehouseItems = [];
    private readonly List<Warehouse> _warehouses = [];
    private readonly List<CoveringWarehouse> _covering = [];

    [Fact]
    public async Task DistributeAsync_MovesLineToHighestTierDiscountWarehouse()
    {
        var pharmacy = CreatePharmacy();
        var low = SeedWarehouse(cashTier: 5);
        var high = SeedWarehouse(cashTier: 10);
        var lowItem = SeedItem(low, listPrice: 100m, quantity: 100);
        SeedItem(high, listPrice: 100m, quantity: 100);
        SeedCart(pharmacy, lowItem, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.DistributeAsync(new CartPaymentTermRequestDto { PaymentTerm = PaymentTerm.Cash });

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsReady);
        var group = Assert.Single(result.Data.Warehouses);
        Assert.Equal(high.Id, group.WarehouseId);
        Assert.Equal(180m, group.TotalNetAmount);
        Assert.Equal(high.Id, _warehouseItems.Single(item => item.Id == Assert.Single(_cartItems).WarehouseItemId).WarehouseId);
    }

    [Fact]
    public async Task DistributeAsync_SplitsLineWhenBestWarehouseStockIsNotEnough()
    {
        var pharmacy = CreatePharmacy();
        var high = SeedWarehouse(cashTier: 10);
        var low = SeedWarehouse(cashTier: 5);
        var highItem = SeedItem(high, listPrice: 100m, quantity: 3);
        var lowItem = SeedItem(low, listPrice: 100m, quantity: 100);
        SeedCart(pharmacy, lowItem, quantity: 5);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.DistributeAsync(null);

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsReady);
        Assert.Equal(2, _cartItems.Count);
        Assert.Equal(3, _cartItems.Single(item => item.WarehouseItemId == highItem.Id).Quantity);
        Assert.Equal(2, _cartItems.Single(item => item.WarehouseItemId == lowItem.Id).Quantity);
        Assert.Equal(460m, result.Data.TotalNetAmount);
    }

    [Fact]
    public async Task DistributeAsync_WhenNoWarehouseCanSupply_KeepsOriginalLine()
    {
        var pharmacy = CreatePharmacy();
        var warehouse = SeedWarehouse(cashTier: 10);
        var item = SeedItem(warehouse, listPrice: 100m, quantity: 100, expiryDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1));
        SeedCart(pharmacy, item, quantity: 2);
        var originalItemId = Assert.Single(_cartItems).Id;
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.DistributeAsync(null);

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsReady);
        Assert.Equal(originalItemId, Assert.Single(_cartItems).Id);
        Assert.Contains(result.Data.Issues, issue => issue.Code == "Expired");
    }

    [Fact]
    public async Task CheckAsync_BelowMinimum_ReturnsSuggestionAndNotReady()
    {
        var pharmacy = CreatePharmacy();
        var warehouse = SeedWarehouse(cashTier: 10, minOrderAmount: 500m);
        var item = SeedItem(warehouse, listPrice: 100m, quantity: 100);
        SeedCart(pharmacy, item, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.CheckAsync(null);

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsReady);
        var group = Assert.Single(result.Data.Warehouses);
        Assert.False(group.MeetsMinimum);
        Assert.Equal(180m, group.TotalNetAmount);
        Assert.Equal(320m, group.AmountBelowMinimum);
        Assert.Contains("320.00", group.MinimumSuggestion);
        Assert.Contains(result.Data.Issues, issue => issue.Code == "BelowMinimumOrder");
    }

    [Fact]
    public async Task CheckAsync_CreditTerm_WhenPharmacyNotEligible_Returns403()
    {
        var pharmacy = CreatePharmacy(creditEligible: false);
        var warehouse = SeedWarehouse(cashTier: 10, credit15: 5m, creditEnabled: true);
        var item = SeedItem(warehouse, listPrice: 100m, quantity: 100);
        SeedCart(pharmacy, item, quantity: 1);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.CheckAsync(new CartPaymentTermRequestDto { PaymentTerm = PaymentTerm.Credit15 });

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task CheckAsync_CreditTerm_WhenEligible_SavesTermAndUsesCreditDiscount()
    {
        var pharmacy = CreatePharmacy(creditEligible: true);
        var warehouse = SeedWarehouse(cashTier: 10, credit15: 5m, creditEnabled: true);
        var item = SeedItem(warehouse, listPrice: 100m, quantity: 100);
        var cart = SeedCart(pharmacy, item, quantity: 2);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.CheckAsync(new CartPaymentTermRequestDto { PaymentTerm = PaymentTerm.Credit15 });

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsReady);
        Assert.Equal(PaymentTerm.Credit15, cart.PaymentTerm);
        Assert.Equal(PaymentTerm.Credit15, result.Data.PaymentTerm);
        Assert.Equal(190m, result.Data.TotalNetAmount);
    }

    [Fact]
    public async Task CheckAsync_InsufficientStock_FlagsLineAndExcludesItFromTotal()
    {
        var pharmacy = CreatePharmacy();
        var warehouse = SeedWarehouse(cashTier: 10);
        var item = SeedItem(warehouse, listPrice: 100m, quantity: 1);
        SeedCart(pharmacy, item, quantity: 5);
        var sut = CreateSut(AdminAccess(pharmacy));

        var result = await sut.CheckAsync(null);

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsReady);
        Assert.Equal(0m, result.Data.TotalNetAmount);
        var checkedItem = Assert.Single(Assert.Single(result.Data.Warehouses).Items);
        Assert.False(checkedItem.IsAvailable);
        Assert.Contains("InsufficientStock", checkedItem.Issues);
    }

    private PharmacyCartService CreateSut(PharmacyAccessContext access)
    {
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved."));
        _coveringWarehouses.Setup(x => x.GetCoveringWarehousesAsync(It.IsAny<Point>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_covering);
        _searchRepository.Setup(x => x.GetItemsByBarcodeAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> warehouseIds, string barcode, CancellationToken _) =>
                (IReadOnlyList<WarehouseItem>)_warehouseItems
                    .Where(item => warehouseIds.Contains(item.WarehouseId) && item.Barcode == barcode
                        && item.QuantityOnHand > 0
                        && (item.ExpiryDate == null || item.ExpiryDate >= DateOnly.FromDateTime(DateTime.UtcNow)))
                    .ToList());
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new PharmacyCartService(_pharmacyAccess.Object, CreateRepository(_carts, cart => cart.Id),
            CreateRepository(_cartItems, item => item.Id), CreateRepository(_warehouseItems, item => item.Id),
            CreateRepository(_warehouses, warehouse => warehouse.Id),
            CreateRepository(new List<WarehouseServiceArea>(), area => area.Id),
            _coveringWarehouses.Object, _searchRepository.Object, _unitOfWork.Object);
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

    private Warehouse SeedWarehouse(int cashTier, decimal? credit15 = null, bool creditEnabled = false, decimal minOrderAmount = 0)
    {
        var warehouse = new Warehouse("warehouse@example.com", "01000000000", "Warehouse", "Owner",
            "Warehouse", "license.png", "Cairo", "Warehouse Street", "01000000001", "01000000002")
        {
            Id = Guid.NewGuid()
        };
        warehouse.Approve(Guid.NewGuid());
        warehouse.SetMinimumOrderAmount(minOrderAmount);
        if (creditEnabled)
            warehouse.EnableCreditPurchase();
        _warehouses.Add(warehouse);
        _covering.Add(new CoveringWarehouse
        {
            Warehouse = warehouse,
            Connection = new WarehouseConnection(warehouse.Id, ConnectionMode.ReadWrite, "1.0.0"),
            Pricing = WarehousePricing.Create(warehouse.Id, cashTier, credit15DiscountPercentage: credit15),
            DistanceKm = 1.5
        });
        return warehouse;
    }

    private WarehouseItem SeedItem(Warehouse warehouse, decimal listPrice, decimal quantity, DateOnly? expiryDate = null)
    {
        var item = WarehouseItem.CreateFromSync(warehouse.Id, "6221234567890", "Item name", quantityOnHand: quantity,
            listPrice: listPrice, discountPercentage: 20m, nameEn: "Item", expiryDate: expiryDate);
        _warehouseItems.Add(item);
        return item;
    }

    private Cart SeedCart(Pharmacy pharmacy, WarehouseItem item, int quantity)
    {
        var cart = new Cart(pharmacy.Id, null);
        _carts.Add(cart);
        _cartItems.Add(new CartItem(cart.Id, item.Id, quantity));
        return cart;
    }

    private static PharmacyAccessContext AdminAccess(Pharmacy pharmacy) =>
        new(pharmacy.Id, MemberRole.PharmacyAdmin, pharmacy);

    private static Pharmacy CreatePharmacy(bool creditEligible = false)
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy", "01000000001", "01000000002",
            "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", 30.05, 31.25)
        {
            Id = Guid.NewGuid()
        };
        pharmacy.Approve(Guid.NewGuid());
        pharmacy.SetCreditEligibility(creditEligible);
        return pharmacy;
    }
}
