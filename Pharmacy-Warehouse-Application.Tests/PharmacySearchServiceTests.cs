using Moq;
using NetTopologySuite.Geometries;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.pharmacy_searchdtos;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacySearchServiceTests
{
    private readonly Mock<IPharmacySearchRepository> _repository = new();
    private readonly Mock<ICoveringWarehouseService> _coveringWarehouses = new();
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private Point? _coveringLocation;

    [Fact]
    public async Task SearchAsync_Cash_UsesTierDiscountOnlyAndIgnoresItemDiscount()
    {
        var pharmacy = CreatePharmacy();
        var warehouse = CreateWarehouse();
        var item = CreateItem(warehouse.Id, listPrice: 100m, itemDiscount: 20m);
        var sut = CreateSut(AdminAccess(pharmacy), [Covering(warehouse, cashTier: 10)], [item]);

        var result = await sut.SearchAsync(new PharmacySearchQuery { Q = "Item", PaymentTerm = PaymentTerm.Cash });

        Assert.True(result.Succeeded);
        var offer = Assert.Single(result.Data!.Items);
        Assert.Equal(10m, offer.DiscountPercentage);
        Assert.Equal(10m, offer.PaymentTermDiscountPercentage);
        Assert.Equal(20m, offer.ItemDiscountPercentage);
        Assert.Equal(90m, offer.NetPrice);
    }

    [Fact]
    public async Task SearchAsync_Credit_WhenPharmacyNotEligible_ReturnsEmptyWithoutSearching()
    {
        var pharmacy = CreatePharmacy(creditEligible: false);
        var warehouse = CreateWarehouse(creditEnabled: true);
        var item = CreateItem(warehouse.Id, listPrice: 100m, itemDiscount: 20m);
        var sut = CreateSut(AdminAccess(pharmacy), [Covering(warehouse, cashTier: 10, credit15: 5m)], [item]);

        var result = await sut.SearchAsync(new PharmacySearchQuery { Q = "Item", PaymentTerm = PaymentTerm.Credit15 });

        Assert.True(result.Succeeded);
        Assert.Empty(result.Data!.Items);
        Assert.Equal(0, result.Data.TotalCount);
        _coveringWarehouses.Verify(x => x.GetCoveringWarehousesAsync(It.IsAny<Point>(), It.IsAny<CancellationToken>()), Times.Never);
        _repository.Verify(x => x.SearchItemsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SearchAsync_Credit_WhenPharmacyEligible_UsesCreditDiscountOnly()
    {
        var pharmacy = CreatePharmacy(creditEligible: true);
        var warehouse = CreateWarehouse(creditEnabled: true);
        var item = CreateItem(warehouse.Id, listPrice: 100m, itemDiscount: 20m);
        var sut = CreateSut(AdminAccess(pharmacy), [Covering(warehouse, cashTier: 10, credit15: 5m)], [item]);

        var result = await sut.SearchAsync(new PharmacySearchQuery { Q = "Item", PaymentTerm = PaymentTerm.Credit15 });

        Assert.True(result.Succeeded);
        var offer = Assert.Single(result.Data!.Items);
        Assert.Equal(5m, offer.DiscountPercentage);
        Assert.Equal(95m, offer.NetPrice);
    }

    [Fact]
    public async Task SearchAsync_BranchEmployee_UsesBranchLocationForCoverage()
    {
        var pharmacy = CreatePharmacy();
        var branch = CreateBranch(pharmacy.Id, latitude: 31.00, longitude: 32.00);
        var warehouse = CreateWarehouse();
        var item = CreateItem(warehouse.Id, listPrice: 100m, itemDiscount: 0m);
        var sut = CreateSut(EmployeeAccess(pharmacy, branch), [Covering(warehouse, cashTier: 10)], [item]);

        var result = await sut.SearchAsync(new PharmacySearchQuery { Q = "Item", PaymentTerm = PaymentTerm.Cash });

        Assert.True(result.Succeeded);
        Assert.Single(result.Data!.Items);
        Assert.NotNull(_coveringLocation);
        Assert.Equal(branch.LocationPin.X, _coveringLocation!.X);
        Assert.Equal(branch.LocationPin.Y, _coveringLocation.Y);
    }

    [Fact]
    public async Task SearchAsync_ExpiredItem_IsNotOffered()
    {
        var pharmacy = CreatePharmacy();
        var warehouse = CreateWarehouse();
        var expired = CreateItem(warehouse.Id, listPrice: 100m, itemDiscount: 0m, expiryDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1));
        var valid = CreateItem(warehouse.Id, listPrice: 80m, itemDiscount: 0m, expiryDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30));
        var sut = CreateSut(AdminAccess(pharmacy), [Covering(warehouse, cashTier: 10)], [expired, valid]);

        var result = await sut.SearchAsync(new PharmacySearchQuery { Q = "Item", PaymentTerm = PaymentTerm.Cash });

        Assert.True(result.Succeeded);
        var offer = Assert.Single(result.Data!.Items);
        Assert.Equal(valid.Id, offer.WarehouseItemId);
    }

    private PharmacySearchService CreateSut(PharmacyAccessContext access, IReadOnlyList<CoveringWarehouse> covering, IReadOnlyList<WarehouseItem> items)
    {
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved."));
        _coveringWarehouses.Setup(x => x.GetCoveringWarehousesAsync(It.IsAny<Point>(), It.IsAny<CancellationToken>()))
            .Callback<Point, CancellationToken>((location, _) => _coveringLocation = location)
            .ReturnsAsync(covering);
        _repository.Setup(x => x.SearchItemsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);
        return new PharmacySearchService(_repository.Object, _coveringWarehouses.Object, _pharmacyAccess.Object);
    }

    private static CoveringWarehouse Covering(Warehouse warehouse, int cashTier, decimal? credit15 = null) => new()
    {
        Warehouse = warehouse,
        Connection = new WarehouseConnection(warehouse.Id, ConnectionMode.ReadWrite, "1.0.0"),
        Pricing = WarehousePricing.Create(warehouse.Id, cashTier, credit15DiscountPercentage: credit15),
        DistanceKm = 1.5
    };

    private static WarehouseItem CreateItem(Guid warehouseId, decimal listPrice, decimal itemDiscount, DateOnly? expiryDate = null) =>
        WarehouseItem.CreateFromSync(warehouseId, "6221234567890", "Item name", quantityOnHand: 100,
            listPrice: listPrice, discountPercentage: itemDiscount, nameEn: "Item", expiryDate: expiryDate);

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

    private static PharmacyBranch CreateBranch(Guid parentPharmacyId, double latitude, double longitude)
    {
        var branch = new PharmacyBranch(parentPharmacyId, "Branch", "01000000001", "01000000002", "01000000003",
            "Cairo", "Nasr City", "Branch Street", "license.png", latitude, longitude);
        branch.Approve(Guid.NewGuid());
        return branch;
    }

    private static Warehouse CreateWarehouse(bool creditEnabled = false)
    {
        var warehouse = new Warehouse("warehouse@example.com", "01000000000", "Warehouse", "Owner",
            "Warehouse", "license.png", "Cairo", "Warehouse Street", "01000000001", "01000000002")
        {
            Id = Guid.NewGuid()
        };
        warehouse.Approve(Guid.NewGuid());
        if (creditEnabled)
            warehouse.EnableCreditPurchase();
        return warehouse;
    }
}
