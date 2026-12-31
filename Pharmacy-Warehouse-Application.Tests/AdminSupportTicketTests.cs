using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.DTO.Support;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.supportenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class AdminSupportTicketTests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<User> _users = [];
    private readonly List<SupportTicket> _tickets = [];
    private readonly List<SupportMessage> _messages = [];
    private readonly List<Order> _orders = [];
    private readonly List<OrderStatusHistory> _history = [];
    private readonly List<Notification> _notifications = [];
    private readonly Admin _admin = new("admin@example.com", "01000000008", "Admin", "User", AdminRole.SupportAdmin)
    {
        Id = Guid.NewGuid()
    };
    private readonly Guid _pharmacyId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();

    [Fact]
    public async Task ResolveTicketAsync_AgreedCancellation_CancelsOrderAndNotifiesBothSides()
    {
        var (ticket, order) = SeedCancellationTicket(agreed: true);
        var sut = CreateSut();

        var result = await sut.ResolveTicketAsync(ticket.Id, new ResolveSupportTicketRequestDto());

        Assert.True(result.Succeeded);
        Assert.Equal(SupportTicketStatus.Resolved, result.Data!.Status);
        Assert.Equal(OrderStatus.Canceled, order.Status);
        Assert.Single(_history);
        Assert.Contains(_notifications, notification => notification.UserId == _pharmacyId);
        Assert.Contains(_notifications, notification => notification.UserId == _warehouseId);
    }

    [Fact]
    public async Task ResolveTicketAsync_WithoutAgreement_Returns409AndKeepsOrder()
    {
        var (ticket, order) = SeedCancellationTicket(agreed: false);
        var sut = CreateSut();

        var result = await sut.ResolveTicketAsync(ticket.Id, new ResolveSupportTicketRequestDto());

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal(OrderStatus.New, order.Status);
    }

    [Fact]
    public async Task ResolveTicketAsync_CancelOrderFalse_ResolvesWithoutCanceling()
    {
        var (ticket, order) = SeedCancellationTicket(agreed: false);
        var sut = CreateSut();

        var result = await sut.ResolveTicketAsync(ticket.Id, new ResolveSupportTicketRequestDto { CancelOrder = false });

        Assert.True(result.Succeeded);
        Assert.Equal(SupportTicketStatus.Resolved, result.Data!.Status);
        Assert.Equal(OrderStatus.New, order.Status);
    }

    [Fact]
    public async Task ResolveTicketAsync_ShippedOrder_Returns409()
    {
        var (ticket, order) = SeedCancellationTicket(agreed: true);
        order.Accept();
        order.StartProcessing();
        order.Ship();
        var sut = CreateSut();

        var result = await sut.ResolveTicketAsync(ticket.Id, new ResolveSupportTicketRequestDto());

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public async Task GetTicketsAsync_FilterByType_ReturnsMatchingOnly()
    {
        SeedCancellationTicket(agreed: false);
        _tickets.Add(new SupportTicket(_pharmacyId, SupportTicketType.General, null, "Question"));
        var sut = CreateSut();

        var result = await sut.GetTicketsAsync(new SupportTicketListQuery { Type = SupportTicketType.General });

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Data!.TotalCount);
    }

    private (SupportTicket Ticket, Order Order) SeedCancellationTicket(bool agreed)
    {
        var order = new Order(_pharmacyId, null, _warehouseId, PaymentTerm.Cash, minOrderAmountSnapshot: 0);
        _orders.Add(order);
        var ticket = new SupportTicket(_pharmacyId, SupportTicketType.OrderCancellation, order.Id, "Please cancel");
        if (agreed)
            ticket.AgreeCancellation(_warehouseId);
        _tickets.Add(ticket);
        _messages.Add(new SupportMessage(ticket.Id, _pharmacyId, "Ordered by mistake."));
        return (ticket, order);
    }

    private AdminSupportTicketService CreateSut()
    {
        if (!_users.Contains(_admin))
            _users.Add(_admin);
        _currentUser.SetupGet(x => x.UserId).Returns(_admin.Id);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new AdminSupportTicketService(_currentUser.Object,
            CreateRepository(_users, user => user.Id), CreateRepository(_tickets, ticket => ticket.Id),
            CreateRepository(_messages, message => message.Id), CreateRepository(_orders, order => order.Id),
            CreateRepository(_history, history => history.Id),
            CreateRepository(_notifications, notification => notification.Id), _unitOfWork.Object);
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
