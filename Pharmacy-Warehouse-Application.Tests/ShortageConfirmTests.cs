using System.Linq.Expressions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NetTopologySuite.Geometries;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.Pharmacy.Shortage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class ShortageConfirmTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<ICoveringWarehouseService> _covering = new();
    private readonly Mock<IPharmacyCartService> _cart = new();
    private readonly List<WarehouseItem> _items = [];
    private readonly List<AddCartItemDto> _added = [];

    [Fact]
    public async Task ConfirmImportAsync_PicksLowestNetPriceOffer()
    {
        var expensive = CreateWarehouse("expensive@example.com", "01000000005");
        var cheap = CreateWarehouse("cheap@example.com", "01000000009");
        _items.Add(WarehouseItem.CreateFromSync(expensive.Id, "6221000000001", "بانادول", 100, 100, 0, "Panadol Extra"));
        var cheapItem = WarehouseItem.CreateFromSync(cheap.Id, "6221000000001", "بانادول", 100, 100, 0, "Panadol Extra");
        _items.Add(cheapItem);
        SetupCovering(
            (expensive, WarehousePricing.Create(expensive.Id, 5)),
            (cheap, WarehousePricing.Create(cheap.Id, 10)));
        var sut = CreateSut();

        var result = await sut.ConfirmImportAsync(new ConfirmShortageImportRequestDto
        {
            Lines = [new ConfirmShortageLineDto { Barcode = "6221000000001", Quantity = 6 }]
        });

        Assert.True(result.Succeeded);
        var line = Assert.Single(result.Data!.Lines);
        Assert.True(line.Added);
        Assert.Equal(cheap.Id, line.WarehouseId);
        Assert.Equal(90m, line.NetUnitPrice);
        Assert.Equal(cheapItem.Id, Assert.Single(_added).WarehouseItemId);
    }

    [Fact]
    public async Task ConfirmImportAsync_NoCoveringWarehouse_NotAddedWithReason()
    {
        var warehouse = CreateWarehouse("far@example.com", "01000000005");
        _items.Add(WarehouseItem.CreateFromSync(warehouse.Id, "6221000000001", "بانادول", 100, 100, 0, "Panadol Extra"));
        SetupCovering();
        var sut = CreateSut();

        var result = await sut.ConfirmImportAsync(new ConfirmShortageImportRequestDto
        {
            Lines = [new ConfirmShortageLineDto { Barcode = "6221000000001", Quantity = 6 }]
        });

        Assert.True(result.Succeeded);
        var line = Assert.Single(result.Data!.Lines);
        Assert.False(line.Added);
        Assert.Contains("covering", line.Reason);
        Assert.Empty(_added);
    }

    [Fact]
    public async Task ConfirmImportAsync_EmptyLines_Returns400()
    {
        var sut = CreateSut();

        var result = await sut.ConfirmImportAsync(new ConfirmShortageImportRequestDto { Lines = [] });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    private void SetupCovering(params (Warehouse Warehouse, WarehousePricing Pricing)[] entries)
    {
        _covering.Setup(x => x.GetCoveringWarehousesAsync(It.IsAny<Point>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(entries.Select(entry => new CoveringWarehouse
            {
                Warehouse = entry.Warehouse,
                Connection = null!,
                Pricing = entry.Pricing,
                DistanceKm = 1
            }).ToList());
    }

    private ShortageImportService CreateSut()
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy", "01000000001", "01000000002",
            "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", 30.05, 31.25)
        {
            Id = Guid.NewGuid()
        };
        pharmacy.Approve(Guid.NewGuid());
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(
                new PharmacyAccessContext(pharmacy.Id, MemberRole.PharmacyAdmin, pharmacy), "Pharmacy access resolved."));
        _cart.Setup(x => x.AddItemAsync(It.IsAny<AddCartItemDto>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .Callback<AddCartItemDto, Guid?, CancellationToken>((request, _, _) => _added.Add(request))
            .ReturnsAsync(ServiceResult<CartDto>.Success(new CartDto(), "Item added to cart."));

        return new ShortageImportService(_pharmacyAccess.Object,
            CreateRepository(new List<Drug>(), drug => drug.Id), CreateRepository(_items, item => item.Id),
            CreateRepository(new List<PharmacyBranch>(), branch => branch.Id),
            _covering.Object, _cart.Object, NullLogger<ShortageImportService>.Instance);
    }

    private static Warehouse CreateWarehouse(string email, string phone)
    {
        var warehouse = new Warehouse(email, phone, "Warehouse", "Owner", "Main warehouse", "license.png",
            "Cairo", "Warehouse Street", "01000000006", "01000000007")
        {
            Id = Guid.NewGuid()
        };
        warehouse.Approve(Guid.NewGuid());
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
