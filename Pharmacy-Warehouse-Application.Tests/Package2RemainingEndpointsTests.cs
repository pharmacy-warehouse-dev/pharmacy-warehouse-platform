using AutoMapper;
using Moq;
using NetTopologySuite.Geometries;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class Package2RemainingEndpointsTests
{
    private readonly Mock<ICancellableRepository<Pharmacy>> _pharmacies = new();
    private readonly Mock<ICancellableRepository<AdminAuditLog>> _auditLogs = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();

    [Fact]
    public async Task SetPharmacyCreditEligibility_WhenEligible_SetsFlagAndAudits()
    {
        var pharmacy = CreatePharmacy();
        var sut = CreateAdminService(pharmacy);
        _currentUser.SetupGet(x => x.UserId).Returns(Guid.NewGuid());

        var result = await sut.SetPharmacyCreditEligibilityAsync(pharmacy.Id, new UpdateCreditEligibilityDto { CreditEligible = true });

        Assert.True(result.Succeeded);
        Assert.True(pharmacy.CreditEligible);
        Assert.True(result.Data!.Pharmacy.CreditEligible);
        _auditLogs.Verify(x => x.AddAsync(It.Is<AdminAuditLog>(log => log.Action == "PharmacyCreditEligibilityChanged"), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SetPharmacyCreditEligibility_WhenUnchanged_IsIdempotentWithoutAudit()
    {
        var pharmacy = CreatePharmacy();
        pharmacy.SetCreditEligibility(true);
        var sut = CreateAdminService(pharmacy);
        _currentUser.SetupGet(x => x.UserId).Returns(Guid.NewGuid());

        var result = await sut.SetPharmacyCreditEligibilityAsync(pharmacy.Id, new UpdateCreditEligibilityDto { CreditEligible = true });

        Assert.True(result.Succeeded);
        Assert.True(pharmacy.CreditEligible);
        _auditLogs.Verify(x => x.AddAsync(It.IsAny<AdminAuditLog>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetPharmacyCreditEligibility_WhenPharmacyMissing_Returns404()
    {
        var sut = CreateAdminService(null);
        _currentUser.SetupGet(x => x.UserId).Returns(Guid.NewGuid());

        var result = await sut.SetPharmacyCreditEligibilityAsync(Guid.NewGuid(), new UpdateCreditEligibilityDto { CreditEligible = true });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task SetPharmacyCreditEligibility_WhenFlagOmitted_Returns400()
    {
        var pharmacy = CreatePharmacy();
        var sut = CreateAdminService(pharmacy);
        _currentUser.SetupGet(x => x.UserId).Returns(Guid.NewGuid());

        var result = await sut.SetPharmacyCreditEligibilityAsync(pharmacy.Id, new UpdateCreditEligibilityDto());

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        Assert.False(pharmacy.CreditEligible);
    }

    [Fact]
    public async Task GetCoveringWarehouses_FiltersByApprovalVisibilityConnectionAndPolygon()
    {
        var pharmacy = CreatePharmacy(creditEligible: true);
        var included = CreateWarehouse("Included", approved: true);
        included.EnableCreditPurchase();
        var pending = CreateWarehouse("Pending", approved: false);
        var hidden = CreateWarehouse("Hidden", approved: true);
        hidden.DisableSearch();
        var disconnected = CreateWarehouse("Disconnected", approved: true);
        var outside = CreateWarehouse("Outside", approved: true);
        var notOrderable = CreateWarehouse("Not orderable", approved: true);
        notOrderable.DisableOrderReceiving();

        var warehouses = new List<Warehouse> { included, pending, hidden, disconnected, outside, notOrderable };
        var areas = warehouses.Select(warehouse => CreateServiceArea(warehouse, coversPharmacy: warehouse != outside)).ToList();
        var connections = warehouses.Where(warehouse => warehouse != disconnected).Select(CreateOnlineConnection).ToList();
        var sut = CreateWarehouseService(new PharmacyAccessContext(pharmacy.Id, MemberRole.PharmacyAdmin, pharmacy), warehouses, areas, connections);

        var result = await sut.GetCoveringWarehousesAsync();

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Data!.Count);
        var includedDto = Assert.Single(result.Data, warehouse => warehouse.Id == included.Id);
        Assert.True(includedDto.CreditPurchaseEnabled);
        Assert.True(includedDto.CreditAvailable);
        var notOrderableDto = Assert.Single(result.Data, warehouse => warehouse.Id == notOrderable.Id);
        Assert.False(notOrderableDto.CanReceiveOrders);
        Assert.False(notOrderableDto.CreditAvailable);
    }

    [Fact]
    public async Task GetCoveringWarehouses_WhenPharmacyNotCreditEligible_CreditAvailableIsFalse()
    {
        var pharmacy = CreatePharmacy(creditEligible: false);
        var warehouse = CreateWarehouse("Warehouse", approved: true);
        warehouse.EnableCreditPurchase();
        var sut = CreateWarehouseService(new PharmacyAccessContext(pharmacy.Id, MemberRole.PharmacyAdmin, pharmacy),
            [warehouse], [CreateServiceArea(warehouse, coversPharmacy: true)], [CreateOnlineConnection(warehouse)]);

        var result = await sut.GetCoveringWarehousesAsync();

        var dto = Assert.Single(result.Data!);
        Assert.True(dto.CreditPurchaseEnabled);
        Assert.False(dto.CreditAvailable);
    }

    [Fact]
    public async Task GetCoveringWarehouses_WhenBranchEmployee_UsesBranchLocation()
    {
        var pharmacy = CreatePharmacy(latitude: 31.50, longitude: 32.50);
        var branch = new PharmacyBranch(pharmacy.Id, "Branch", "01000000001", "01000000002", "01000000003",
            "Cairo", "Nasr City", "Branch Street", "license.png", 30.05, 31.25);
        branch.Approve(Guid.NewGuid());
        var employee = new PharmacyEmployee(pharmacy.Id, branch.Id, "employee@example.com", "01000000004", "Branch", "Employee") { Id = Guid.NewGuid() };
        var warehouse = CreateWarehouse("Warehouse", approved: true);
        var sut = CreateWarehouseService(new PharmacyAccessContext(employee.Id, MemberRole.BranchEmployee, pharmacy, employee, branch),
            [warehouse], [CreateServiceArea(warehouse, coversPharmacy: true)], [CreateOnlineConnection(warehouse)]);

        var result = await sut.GetCoveringWarehousesAsync();

        Assert.True(result.Succeeded);
        Assert.Single(result.Data!);
    }

    private AdminService CreateAdminService(Pharmacy? pharmacy)
    {
        _pharmacies.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => pharmacy is not null && pharmacy.Id == id ? pharmacy : null);
        _auditLogs.Setup(x => x.AddAsync(It.IsAny<AdminAuditLog>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new AdminService(_pharmacies.Object, Mock.Of<ICancellableRepository<Warehouse>>(), Mock.Of<ICancellableRepository<Admin>>(),
            _auditLogs.Object, Mock.Of<IMapper>(), _currentUser.Object, Mock.Of<IIdentityUserService>(),
            Mock.Of<INotificationRepository>(), Mock.Of<IPrescriptionRequestRepository>(), _unitOfWork.Object, Mock.Of<IRefreshTokenRepository>());
    }

    private static PharmacyWarehouseService CreateWarehouseService(PharmacyAccessContext access, List<Warehouse> warehouses,
        List<WarehouseServiceArea> areas, List<WarehouseConnection> connections)
    {
        var accessService = new Mock<IPharmacyAccessService>();
        accessService.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(access, "ok"));

        return new PharmacyWarehouseService(accessService.Object, CreateRepository(warehouses), CreateRepository(areas), CreateRepository(connections));
    }

    private static ICancellableRepository<T> CreateRepository<T>(List<T> items) where T : class
    {
        var repository = new Mock<ICancellableRepository<T>>();
        repository.Setup(x => x.Query()).Returns(items.AsQueryable());
        repository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<T>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<T> query, CancellationToken _) => query.ToList());
        return repository.Object;
    }

    private static Pharmacy CreatePharmacy(bool creditEligible = false, double latitude = 30.05, double longitude = 31.25)
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy", "01000000001", "01000000002",
            "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", latitude, longitude)
        {
            Id = Guid.NewGuid()
        };
        pharmacy.Approve(Guid.NewGuid());
        pharmacy.SetCreditEligibility(creditEligible);
        return pharmacy;
    }

    private static Warehouse CreateWarehouse(string name, bool approved)
    {
        var warehouse = new Warehouse($"{name.Replace(" ", string.Empty).ToLowerInvariant()}@example.com", "01000000000", "Warehouse", "Owner",
            name, "license.png", "Cairo", "Warehouse Street", "01000000001", "01000000002")
        {
            Id = Guid.NewGuid()
        };

        if (approved)
            warehouse.Approve(Guid.NewGuid());

        return warehouse;
    }

    private static WarehouseServiceArea CreateServiceArea(Warehouse warehouse, bool coversPharmacy)
    {
        var ring = coversPharmacy
            ? new LinearRing([new Coordinate(31.00, 29.90), new Coordinate(31.50, 29.90), new Coordinate(31.50, 30.20), new Coordinate(31.00, 30.20), new Coordinate(31.00, 29.90)])
            : new LinearRing([new Coordinate(32.00, 31.00), new Coordinate(32.50, 31.00), new Coordinate(32.50, 31.50), new Coordinate(32.00, 31.50), new Coordinate(32.00, 31.00)]);
        var area = new WarehouseServiceArea(Guid.NewGuid(), warehouse.Id, new Polygon(ring) { SRID = 4326 });
        if (warehouse.IsActive)
            area.Approve(warehouse, Guid.NewGuid());
        return area;
    }

    private static WarehouseConnection CreateOnlineConnection(Warehouse warehouse)
    {
        var connection = new WarehouseConnection(warehouse.Id, ConnectionMode.ReadOnly, "1.0.0");
        connection.RecordHeartbeat(DateTimeOffset.UtcNow);
        return connection;
    }
}
