using pharmacy_warehouse_Domain.Enums.supportenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class SupportTicketDomainTests
{
    [Fact]
    public void CancellationTicket_WithoutOrder_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new SupportTicket(Guid.NewGuid(), SupportTicketType.OrderCancellation, null, "Cancel my order"));
    }

    [Fact]
    public void GeneralTicket_WithoutOrder_IsAllowed()
    {
        var ticket = new SupportTicket(Guid.NewGuid(), SupportTicketType.General, null, "Question");

        Assert.Equal(SupportTicketStatus.Open, ticket.Status);
    }

    [Fact]
    public void StatusFlow_OpenInProgressResolvedClosed()
    {
        var ticket = CreateTicket();

        ticket.MarkInProgress();
        Assert.Equal(SupportTicketStatus.InProgress, ticket.Status);

        ticket.Resolve();
        Assert.Equal(SupportTicketStatus.Resolved, ticket.Status);
        Assert.NotNull(ticket.ResolvedAt);

        ticket.Close();
        Assert.Equal(SupportTicketStatus.Closed, ticket.Status);
    }

    [Fact]
    public void Reopen_ResolvedTicket_ReturnsToInProgress()
    {
        var ticket = CreateTicket();
        ticket.Resolve();

        ticket.Reopen();

        Assert.Equal(SupportTicketStatus.InProgress, ticket.Status);
        Assert.Null(ticket.ResolvedAt);
    }

    [Fact]
    public void AgreeCancellation_OtherSide_SetsAgreement()
    {
        var ticket = CreateTicket();

        ticket.AgreeCancellation(Guid.NewGuid());

        Assert.True(ticket.CancellationAgreed);
        Assert.NotNull(ticket.CancellationAgreedAt);
    }

    [Fact]
    public void AgreeCancellation_Opener_Throws()
    {
        var openerId = Guid.NewGuid();
        var ticket = new SupportTicket(openerId, SupportTicketType.OrderCancellation, Guid.NewGuid(), "Cancel");

        Assert.Throws<InvalidOperationException>(() => ticket.AgreeCancellation(openerId));
    }

    [Fact]
    public void Close_OpenTicket_Throws()
    {
        var ticket = CreateTicket();

        Assert.Throws<InvalidOperationException>(() => ticket.Close());
    }

    [Fact]
    public void IsOverdue_After48HoursOpen_IsTrue()
    {
        var ticket = CreateTicket();

        Assert.False(ticket.IsOverdue(ticket.CreatedAt.AddHours(47)));
        Assert.True(ticket.IsOverdue(ticket.CreatedAt.AddHours(49)));
    }

    private static SupportTicket CreateTicket() =>
        new(Guid.NewGuid(), SupportTicketType.OrderCancellation, Guid.NewGuid(), "Cancel my order");
}
