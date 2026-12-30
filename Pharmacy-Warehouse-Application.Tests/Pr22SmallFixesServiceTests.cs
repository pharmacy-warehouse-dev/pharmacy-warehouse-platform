using System.Security.Claims;
using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.agentcateloguedtos;
using Pharmacy_Warehouse_Application.DTO.drugs;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class Pr22SmallFixesServiceTests
{
    private readonly Mock<IAdminDrugRepository> _drugRepository = new();
    private readonly Mock<IWarehousePortalRepository> _portalRepository = new();
    private readonly Mock<IAgentCatalogueRepository> _syncRepository = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();

    [Fact]
    public async Task DeactivateDrugAsync_WhenAlreadyInactive_IsIdempotentSuccess()
    {
        var drug = CreateDrug();
        drug.Deactivate(drug);
        _drugRepository.Setup(x => x.GetByIdAsync(drug.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(drug);
        var sut = new AdminDrugService(_drugRepository.Object, _unitOfWork.Object);

        var result = await sut.DeactivateDrugAsync(Principal(UserType.Admin), drug.Id);

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsActive);
        Assert.Equal("Drug deactivated successfully.", result.Message);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReactivateDrugAsync_WhenAlreadyActive_IsIdempotentSuccessWithCorrectMessage()
    {
        var drug = CreateDrug();
        _drugRepository.Setup(x => x.GetByIdAsync(drug.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(drug);
        var sut = new AdminDrugService(_drugRepository.Object, _unitOfWork.Object);

        var result = await sut.reactivateDrugAsync(Principal(UserType.Admin), drug.Id);

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsActive);
        Assert.Equal("Drug reactivated successfully.", result.Message);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReactivateDrugAsync_WhenInactive_ReactivatesWithCorrectMessage()
    {
        var drug = CreateDrug();
        drug.Deactivate(drug);
        _drugRepository.Setup(x => x.GetByIdAsync(drug.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(drug);
        var sut = new AdminDrugService(_drugRepository.Object, _unitOfWork.Object);

        var result = await sut.reactivateDrugAsync(Principal(UserType.Admin), drug.Id);

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsActive);
        Assert.Equal("Drug reactivated successfully.", result.Message);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateDrugAsync_WhenDrugInactive_Returns409()
    {
        var drug = CreateDrug();
        drug.Deactivate(drug);
        _drugRepository.Setup(x => x.GetByIdAsync(drug.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(drug);
        var sut = new AdminDrugService(_drugRepository.Object, _unitOfWork.Object);

        var result = await sut.UpdateDrugAsync(Principal(UserType.Admin), drug.Id,
            new UpdateDrugDto { NameAr = "دواء" });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task CreateDrugAsync_WhenIngredientNameIsWhitespace_Returns400()
    {
        var sut = new AdminDrugService(_drugRepository.Object, _unitOfWork.Object);

        var result = await sut.CreateDrugAsync(Principal(UserType.Admin), new CreateDrugDto
        {
            NameAr = "دواء",
            ActiveIngredients = [new DrugIngredientInputDto { Name = " " }]
        });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        _drugRepository.Verify(x => x.AddDrugAsync(It.IsAny<Drug>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateDrugAsync_WhenActiveIngredientsOmitted_KeepsExistingIngredients()
    {
        var drug = CreateDrug();
        drug.AddActiveIngredient(ActiveIngredient.Create("Paracetamol"));
        _drugRepository.Setup(x => x.GetByIdAsync(drug.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(drug);
        _drugRepository.Setup(x => x.ExistsByNameOrBarcodeAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
                It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        SetupDrugTransaction();
        var sut = new AdminDrugService(_drugRepository.Object, _unitOfWork.Object);

        var result = await sut.UpdateDrugAsync(Principal(UserType.Admin), drug.Id,
            new UpdateDrugDto { NameAr = "دواء محدث", ActiveIngredients = null });

        Assert.True(result.Succeeded);
        Assert.Single(drug.DrugActiveIngredients);
        Assert.Single(result.Data!.ActiveIngredients);
    }

    [Fact]
    public async Task UpdateServiceAreaAsync_WhenNoneExists_CreatesIt()
    {
        var warehouse = CreateWarehouse();
        WarehouseServiceArea? added = null;
        _portalRepository.Setup(x => x.GetWarehouseByIdAsync(warehouse.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(warehouse);
        _portalRepository.Setup(x => x.GetCurrentServiceAreaAsync(warehouse.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((WarehouseServiceArea?)null);
        _portalRepository.Setup(x => x.AddServiceAreaAsync(It.IsAny<WarehouseServiceArea>(), It.IsAny<CancellationToken>()))
            .Callback<WarehouseServiceArea, CancellationToken>((area, _) => added = area)
            .Returns(Task.CompletedTask);
        var sut = new AdminWarehouseControlService(_portalRepository.Object, _unitOfWork.Object);

        var result = await sut.UpdateServiceAreaAsync(Principal(UserType.Admin), warehouse.Id,
            new UpsertWarehouseServiceAreaDto
            {
                Polygon =
                [
                    new GeoCoordinateDto { Latitude = 30.0, Longitude = 31.0 },
                    new GeoCoordinateDto { Latitude = 30.1, Longitude = 31.0 },
                    new GeoCoordinateDto { Latitude = 30.1, Longitude = 31.1 }
                ]
            });

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        Assert.NotNull(added);
        Assert.True(added!.IsActive);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateSettingsAsync_WhenFieldsOmitted_Returns400AndDoesNotZero()
    {
        var sut = new AdminWarehouseControlService(_portalRepository.Object, _unitOfWork.Object);

        var result = await sut.UpdateSettingsAsync(Principal(UserType.Admin), Guid.NewGuid(),
            new UpdateWarehouseSettingsDto());

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        _portalRepository.Verify(x => x.GetWarehouseByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateItemAsync_WhenFieldsOmitted_Returns400AndDoesNotZero()
    {
        var sut = new WarehousePortalService(_portalRepository.Object, _unitOfWork.Object);

        var result = await sut.UpdateItemAsync(Principal(UserType.Warehouse), Guid.NewGuid(),
            new UpdateWarehouseItemDto());

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        _portalRepository.Verify(x => x.GetItemByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SyncAsync_WhenItemIsNull_Returns400()
    {
        var sut = new AgentCatalogueSyncService(_syncRepository.Object, _unitOfWork.Object);

        var result = await sut.SyncAsync(Principal(UserType.Warehouse), new CatalogueSyncRequestDto
        {
            IdempotencyKey = "key-1",
            AgentVersion = "1.0.0",
            Trigger = SyncTrigger.Manual,
            Items = [null!]
        });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        _syncRepository.Verify(x => x.GetWarehouseSyncContextAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private void SetupDrugTransaction()
    {
        _unitOfWork.Setup(x => x.ExecuteInTransactionAsync(
                It.IsAny<Func<CancellationToken, Task<ServiceResult<DrugResponseDto>>>>(),
                It.IsAny<Func<ServiceResult<DrugResponseDto>, bool>>(),
                It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<ServiceResult<DrugResponseDto>>> operation,
                Func<ServiceResult<DrugResponseDto>, bool> _, CancellationToken ct) => operation(ct));
    }

    private static Drug CreateDrug() => Drug.Create("دواء", price: 10, discountPercentage: 0);

    private static Warehouse CreateWarehouse()
    {
        var warehouse = Warehouse.CreateWarehouse(
            "warehouse@test.local", "01000000000", "Owner", "Name", "Warehouse",
            "license.png", "Cairo", "Address", "01000000000", "01000000000", Guid.NewGuid());
        warehouse.Id = Guid.NewGuid();
        return warehouse;
    }

    private static ClaimsPrincipal Principal(UserType role)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Role, role.ToString())
            ],
            authenticationType: "TestAuth",
            nameType: ClaimTypes.Name,
            roleType: ClaimTypes.Role);
        return new ClaimsPrincipal(identity);
    }
}
