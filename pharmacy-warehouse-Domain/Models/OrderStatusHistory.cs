using pharmacy_warehouse_Domain.Enums.orderenums;

namespace pharmacy_warehouse_Domain.Models;

// One status transition of an order, shown in order detail responses.
// FromStatus is null for the creation entry.
public sealed class OrderStatusHistory
{
    private OrderStatusHistory()
    {
    }

    public OrderStatusHistory(Guid orderId, OrderStatus? fromStatus, OrderStatus toStatus, Guid changedByUserId, string? note = null)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Order id is required.", nameof(orderId));
        if (fromStatus is not null && !Enum.IsDefined(fromStatus.Value))
            throw new ArgumentOutOfRangeException(nameof(fromStatus), "From status is not valid.");
        if (!Enum.IsDefined(toStatus))
            throw new ArgumentOutOfRangeException(nameof(toStatus), "To status is not valid.");
        if (changedByUserId == Guid.Empty)
            throw new ArgumentException("Changed by user id is required.", nameof(changedByUserId));

        Id = Guid.NewGuid();
        OrderId = orderId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = null!;
    public OrderStatus? FromStatus { get; private set; }
    public OrderStatus ToStatus { get; private set; }
    public Guid ChangedByUserId { get; private set; }
    public string? Note { get; private set; }
    public DateTime CreatedAt { get; private set; }
}
