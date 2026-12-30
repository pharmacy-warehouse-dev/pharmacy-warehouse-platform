using pharmacy_warehouse_Domain.Enums.supportenums;

namespace pharmacy_warehouse_Domain.Models;

// A support ticket opened by a pharmacy admin, branch employee, or
// warehouse. OrderCancellation and Dispute tickets link an order;
// exceptional order cancellation needs the other side's agreement
// before an admin can resolve it into a cancellation.
public sealed class SupportTicket
{
    private SupportTicket()
    {
    }

    public SupportTicket(Guid openedByUserId, SupportTicketType type, Guid? orderId, string subject)
    {
        if (openedByUserId == Guid.Empty)
            throw new ArgumentException("Opened by user id is required.", nameof(openedByUserId));
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), "Support ticket type is not valid.");
        if (type is SupportTicketType.OrderCancellation or SupportTicketType.Dispute && orderId is null)
            throw new ArgumentException("An order is required for this ticket type.", nameof(orderId));
        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Subject is required.", nameof(subject));

        Id = Guid.NewGuid();
        OpenedByUserId = openedByUserId;
        Type = type;
        OrderId = orderId;
        Subject = subject.Trim();
        Status = SupportTicketStatus.Open;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public Guid OpenedByUserId { get; private set; }
    public User OpenedByUser { get; private set; } = null!;
    public SupportTicketType Type { get; private set; }
    public Guid? OrderId { get; private set; }
    public Order? Order { get; private set; }
    public string Subject { get; private set; }
    public SupportTicketStatus Status { get; private set; }
    public bool CancellationAgreed { get; private set; }
    public Guid? CancellationAgreedByUserId { get; private set; }
    public DateTime? CancellationAgreedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public ICollection<SupportMessage> Messages { get; private set; } = new List<SupportMessage>();

    public bool IsOverdue(DateTime now) =>
        Status is SupportTicketStatus.Open or SupportTicketStatus.InProgress
        && now - CreatedAt > TimeSpan.FromHours(48);

    public void MarkInProgress()
    {
        if (Status == SupportTicketStatus.Open)
            Status = SupportTicketStatus.InProgress;
        Touch();
    }

    public void Reopen()
    {
        EnsureStatus(SupportTicketStatus.Resolved, "reopen");
        Status = SupportTicketStatus.InProgress;
        ResolvedAt = null;
        Touch();
    }

    public void AgreeCancellation(Guid agreedByUserId)
    {
        if (Type != SupportTicketType.OrderCancellation)
            throw new InvalidOperationException("Only an order cancellation ticket can be agreed.");
        if (Status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed)
            throw new InvalidOperationException("A resolved or closed ticket cannot be agreed.");
        if (CancellationAgreed)
            throw new InvalidOperationException("Cancellation is already agreed.");
        if (agreedByUserId == Guid.Empty)
            throw new ArgumentException("Agreed by user id is required.", nameof(agreedByUserId));
        if (agreedByUserId == OpenedByUserId)
            throw new InvalidOperationException("The other side must agree to the cancellation.");

        CancellationAgreed = true;
        CancellationAgreedByUserId = agreedByUserId;
        CancellationAgreedAt = DateTime.UtcNow;
        Touch();
    }

    public void Resolve()
    {
        if (Status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed)
            throw new InvalidOperationException("Ticket is already resolved or closed.");

        Status = SupportTicketStatus.Resolved;
        ResolvedAt = DateTime.UtcNow;
        Touch();
    }

    public void Close()
    {
        EnsureStatus(SupportTicketStatus.Resolved, "close");
        Status = SupportTicketStatus.Closed;
        Touch();
    }

    private void EnsureStatus(SupportTicketStatus expected, string action)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Cannot {action} a ticket with status {Status}.");
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
