using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Support;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.supportenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class SupportTicketPhase1Tests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<User> _users = [];
    private readonly List<Warehouse> _warehouses = [];
    private readonly List<PharmacyEmployee> _employees = [];
    private readonly List<Order> _orders = [];
    private readonly List<SupportTicket> _tickets = [];
    private readonly List<SupportMessage> _messages = [];
    private readonly List<Notification> _notifications = [];
    private readonly Pharmacy _pharmacy = CreatePharmacy();

    [Fact]
    public async Task CreateTicketAsync_CancellationForOwnOrder_CreatesAndNotifiesWarehouse()
    {
        var warehouseId = Guid.NewGuid();
        var order = SeedOrder(_pharmacy.Id, warehouseId);
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateTicketAsync(new CreateSupportTicketRequestDto
        {
            Type = SupportTicketType.OrderCancellation,
            OrderId = order.Id,
            Subject = "Please cancel",
            Body = "We ordered by mistake."
        });

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        Assert.Equal(SupportTicketStatus.Open, result.Data!.Status);
        Assert.Single(result.Data.Messages);
        Assert.Equal(warehouseId, Assert.Single(_notifications).UserId);
    }

    [Fact]
    public async Task CreateTicketAsync_CancellationWithoutOrder_Returns400()
    {
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateTicketAsync(new CreateSupportTicketRequestDto
        {
            Type = SupportTicketType.OrderCancellation,
            Subject = "Cancel",
            Body = "Please."
        });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task CreateTicketAsync_OtherPharmacyOrder_Returns404()
    {
        var order = SeedOrder(Guid.NewGuid(), Guid.NewGuid());
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateTicketAsync(new CreateSupportTicketRequestDto
        {
            Type = SupportTicketType.Dispute,
            OrderId = order.Id,
            Subject = "Dispute",
            Body = "Wrong items."
        });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task CreateTicketAsync_SecondOpenCancellation_Returns409()
    {
        var order = SeedOrder(_pharmacy.Id, Guid.NewGuid());
        _tickets.Add(new SupportTicket(_pharmacy.Id, SupportTicketType.OrderCancellation, order.Id, "First"));
        var sut = CreateSut(AdminAccess());

        var result = await sut.CreateTicketAsync(new CreateSupportTicketRequestDto
        {
            Type = SupportTicketType.OrderCancellation,
            OrderId = order.Id,
            Subject = "Second",
            Body = "Again."
        });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task GetMyTicketsAsync_AdminSeesEmployeeTicketsToo()
    {
        var branch = CreateBranch(_pharmacy.Id);
        var employee = new PharmacyEmployee(_pharmacy.Id, branch.Id, "employee@example.com", "01000000004", "Branch", "Employee")
        {
            Id = Guid.NewGuid()
        };
        _employees.Add(employee);
        _tickets.Add(new SupportTicket(_pharmacy.Id, SupportTicketType.General, null, "Admin ticket"));
        _tickets.Add(new SupportTicket(employee.Id, SupportTicketType.General, null, "Employee ticket"));
        _tickets.Add(new SupportTicket(Guid.NewGuid(), SupportTicketType.General, null, "Other ticket"));
        var sut = CreateSut(AdminAccess());

        var result = await sut.GetMyTicketsAsync(new SupportTicketListQuery());

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Data!.TotalCount);
    }

    private Order SeedOrder(Guid pharmacyId, Guid warehouseId)
    {
        var order = new Order(pharmacyId, null, warehouseId, PaymentTerm.Cash, minOrderAmountSnapshot: 0);
        _orders.Add(order);
        return order;
    }

    private SupportTicketService CreateSut(PharmacyAccessContext access)
    {
        _users.Clear();
        _users.Add(_pharmacy);
        _currentUser.SetupGet(x => x.UserId).Returns(access.UserId);
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved."));
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new SupportTicketService(_currentUser.Object, _pharmacyAccess.Object,
            CreateRepository(_users, user => user.Id), CreateRepository(_warehouses, warehouse => warehouse.Id),
            CreateRepository(_employees, employee => employee.Id), CreateRepository(_orders, order => order.Id),
            CreateRepository(_tickets, ticket => ticket.Id), CreateRepository(_messages, message => message.Id),
            CreateRepository(_notifications, notification => notification.Id), _unitOfWork.Object);
    }

    private PharmacyAccessContext AdminAccess() =>
        new(_pharmacy.Id, MemberRole.PharmacyAdmin, _pharmacy);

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
