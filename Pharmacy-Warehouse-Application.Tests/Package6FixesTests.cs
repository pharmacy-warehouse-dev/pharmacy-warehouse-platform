using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class Package6FixesTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICancellableRepository<Warehouse>> _warehouses = new();
    private readonly Mock<IReturnRepository> _returns = new();
    private readonly Mock<ICommissionService> _commission = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly Pharmacy _pharmacy = CreatePharmacy();
    private readonly Warehouse _warehouse = CreateWarehouse(approved: true);

    [Fact]
    public async Task CreateReturn_OnNonCompletedOrder_Returns409()
    {
        var order = CreateOrder(completed: false);
        SetupPharmacyAccess();
        _returns.Setup(x => x.GetOrderForReturnAsync(order.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        var sut = CreateReturnService();

        var result = await sut.CreateAsync(order.Id, ReturnDto(order.Items.First().Id, 1));

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task CreateReturn_QuantityAboveReceived_Returns409()
    {
        var order = CreateOrder(completed: true);
        SetupPharmacyAccess();
        _returns.Setup(x => x.GetOrderForReturnAsync(order.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);
        _returns.Setup(x => x.GetReservedReturnQuantitiesAsync(order.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int>());
        var sut = CreateReturnService();

        var result = await sut.CreateAsync(order.Id, ReturnDto(order.Items.First().Id, 99));

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task ApproveReturn_PendingWarehouse_Returns403()
    {
        var pending = CreateWarehouse(approved: false);
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.UserId).Returns(pending.Id);
        _warehouses.Setup(x => x.GetByIdAsync(pending.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pending);
        var sut = CreateReturnService();

        var result = await sut.ApproveAsync(Guid.NewGuid());

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task CreateRating_SecondRatingForSameOrder_Returns409()
    {
        var order = CreateOrder(completed: true);
        SetupPharmacyAccess();
        var ratings = new Mock<IRatingRepository>();
        ratings.Setup(x => x.GetOrderAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        ratings.Setup(x => x.ExistsForOrderAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        SetupUnitOfWork<RatingDto>();
        var sut = new RatingService(_pharmacyAccess.Object, _currentUser.Object,
            _warehouses.Object, ratings.Object, _unitOfWork.Object);

        var result = await sut.CreateAsync(order.Id,
            new CreateRatingDto { DeliverySpeed = 5, QuantityAccuracy = 5, Price = 4 });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    private ReturnService CreateReturnService()
    {
        SetupUnitOfWork<ReturnDto>();
        return new ReturnService(_pharmacyAccess.Object, _currentUser.Object,
            _warehouses.Object, _returns.Object, _commission.Object, _unitOfWork.Object);
    }

    private void SetupUnitOfWork<T>()
    {
        _unitOfWork.Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<ServiceResult<T>>>>(),
                It.IsAny<Func<ServiceResult<T>, bool>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<ServiceResult<T>>> operation,
                Func<ServiceResult<T>, bool> _, CancellationToken ct) => operation(ct));
    }

    private void SetupPharmacyAccess()
    {
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(
                new PharmacyAccessContext(_pharmacy.Id, MemberRole.PharmacyAdmin, _pharmacy), "ok"));
    }

    private Order CreateOrder(bool completed)
    {
        var order = new Order(_pharmacy.Id, null, _warehouse.Id, PaymentTerm.Cash, minOrderAmountSnapshot: 500m);
        order.AddItem(new OrderItem(order.Id, Guid.NewGuid(), "6221000000001", "بانادول", "Panadol", 6, 100m, 10m, 90m));
        if (completed)
        {
            order.Accept();
            order.StartProcessing();
            order.Ship();
            order.Complete();
        }
        return order;
    }

    private static CreateReturnRequestDto ReturnDto(Guid orderItemId, int quantity) => new()
    {
        Reason = "Damaged",
        Items = [new CreateReturnItemDto { OrderItemId = orderItemId, Quantity = quantity }]
    };

    private static Pharmacy CreatePharmacy()
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy",
            "01000000001", "01000000002", "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", 30.05, 31.25)
        {
            Id = Guid.NewGuid()
        };
        pharmacy.Approve(Guid.NewGuid());
        return pharmacy;
    }

    private static Warehouse CreateWarehouse(bool approved)
    {
        var warehouse = new Warehouse("warehouse@example.com", "01000000005", "Warehouse", "Owner",
            "Main warehouse", "license.png", "Cairo", "Warehouse Street", "01000000006", "01000000007")
        {
            Id = Guid.NewGuid()
        };
        if (approved)
            warehouse.Approve(Guid.NewGuid());
        return warehouse;
    }
}
