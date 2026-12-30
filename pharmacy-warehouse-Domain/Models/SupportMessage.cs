namespace pharmacy_warehouse_Domain.Models;

public sealed class SupportMessage
{
    private SupportMessage()
    {
    }

    public SupportMessage(Guid ticketId, Guid senderUserId, string body)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket id is required.", nameof(ticketId));
        if (senderUserId == Guid.Empty)
            throw new ArgumentException("Sender user id is required.", nameof(senderUserId));
        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Message body is required.", nameof(body));

        Id = Guid.NewGuid();
        TicketId = ticketId;
        SenderUserId = senderUserId;
        Body = body.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public SupportTicket Ticket { get; private set; } = null!;
    public Guid SenderUserId { get; private set; }
    public User SenderUser { get; private set; } = null!;
    public string Body { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
