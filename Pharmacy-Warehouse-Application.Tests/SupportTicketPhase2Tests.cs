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

public sealed class SupportTicketPhase2Tests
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
    private readonly Warehouse _warehouse = CreateWarehouse();

    [Fact]
    public async Task GetTicketAsync_OtherSideWarehouse_CanSeeOrderTicket()
    {
        var ticket = SeedCancellationTicket();
        var sut = CreateSut(_warehouse.Id);

        var result = await sut.GetTicketAsync(ticket.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(ticket.Id, result.Data!.Id);
    }

    [Fact]
    public async Task GetTicketAsync_UnrelatedWarehouse_Returns404()
    {
        var ticket = SeedCancellationTicket();
        var other = CreateWarehouse("other@example.com", "01000000009");
        _warehouses.Add(other);
        _users.Add(other);
        var sut = CreateSut(other.Id);

        var result = await sut.GetTicketAsync(ticket.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task AddMessageAsync_AdminReply_MovesToInProgressAndNotifiesOpener()
    {
        var ticket = SeedCancellationTicket();
        var admin = new Admin("admin@example.com", "01000000008", "Admin", "User", AdminRole.SupportAdmin)
        {
            Id = Guid.NewGuid()
        };
        _users.Add(admin);
        var sut = CreateSut(admin.Id);

        var result = await sut.AddMessageAsync(ticket.Id, new AddSupportMessageRequestDto { Body = "We are checking." });

        Assert.True(result.Succeeded);
        Assert.Equal(SupportTicketStatus.InProgress, result.Data!.Status);
        Assert.Equal(_pharmacy.Id, Assert.Single(_notifications).UserId);
    }

    [Fact]
    public async Task AddMessageAsync_ClosedTicket_Returns409()
    {
        var ticket = SeedCancellationTicket();
        ticket.Resolve();
        ticket.Close();
        var sut = CreateSut(_pharmacy.Id, AdminAccess());

        var result = await sut.AddMessageAsync(ticket.Id, new AddSupportMessageRequestDto { Body = "Hello?" });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task AgreeCancellationAsync_WarehouseAgrees_NotifiesOpener()
    {
        var ticket = SeedCancellationTicket();
        var sut = CreateSut(_warehouse.Id);

        var result = await sut.AgreeCancellationAsync(ticket.Id);

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.CancellationAgreed);
        Assert.Equal(_pharmacy.Id, Assert.Single(_notifications).UserId);
    }

    [Fact]
    public async Task AgreeCancellationAsync_Opener_Returns403()
    {
        var ticket = SeedCancellationTicket();
        var sut = CreateSut(_pharmacy.Id, AdminAccess());

        var result = await sut.AgreeCancellationAsync(ticket.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task CloseTicketAsync_ResolvedTicket_Closes()
    {
        var ticket = SeedCancellationTicket();
        ticket.Resolve();
        var sut = CreateSut(_pharmacy.Id, AdminAccess());

        var result = await sut.CloseTicketAsync(ticket.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(SupportTicketStatus.Closed, result.Data!.Status);
    }

    private SupportTicket SeedCancellationTicket()
    {
        var order = new Order(_pharmacy.Id, null, _warehouse.Id, PaymentTerm.Cash, minOrderAmountSnapshot: 0);
        _orders.Add(order);
        var ticket = new SupportTicket(_pharmacy.Id, SupportTicketType.OrderCancellation, order.Id, "Please cancel");
        _tickets.Add(ticket);
        _messages.Add(new SupportMessage(ticket.Id, _pharmacy.Id, "Ordered by mistake."));
        return ticket;
    }

    private SupportTicketService CreateSut(Guid currentUserId, PharmacyAccessContext? access = null)
    {
        if (!_users.Contains(_pharmacy))
            _users.Add(_pharmacy);
        if (!_users.Contains(_warehouse))
            _users.Add(_warehouse);
        if (!_warehouses.Contains(_warehouse))
            _warehouses.Add(_warehouse);

        _currentUser.SetupGet(x => x.UserId).Returns(currentUserId);
        if (access is not null)
        {
            _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved."));
        }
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

    private static Warehouse CreateWarehouse(string email = "warehouse@example.com", string phone = "01000000005")
    {
        var warehouse = new Warehouse(email, phone, "Warehouse", "Owner", "Main warehouse", "license.png", "Cairo", "Warehouse Street", "01000000006", "01000000007")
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

