namespace pharmacy_warehouse_Domain.Models;

public sealed class PrescriptionRequestRecipient
{
    private PrescriptionRequestRecipient()
    {
    }

    private PrescriptionRequestRecipient(Guid requestId, Guid pharmacyId, DateTimeOffset deliveredAt)
    {
        if (requestId == Guid.Empty)
            throw new ArgumentException("Request id is required.", nameof(requestId));

        if (pharmacyId == Guid.Empty)
            throw new ArgumentException("Pharmacy id is required.", nameof(pharmacyId));

        Id = Guid.NewGuid();
        PrescriptionRequestId = requestId;
        PharmacyId = pharmacyId;
        DeliveredAt = deliveredAt;
    }

    public Guid Id { get; private set; }
    public Guid PrescriptionRequestId { get; private set; }
    public Guid PharmacyId { get; private set; }
    public DateTimeOffset DeliveredAt { get; private set; }
    public DateTimeOffset? SeenAt { get; private set; }
    public PrescriptionRequest PrescriptionRequest { get; private set; } = null!;
    public Pharmacy Pharmacy { get; private set; } = null!;

    public static PrescriptionRequestRecipient Create(Guid requestId, Guid pharmacyId, DateTimeOffset deliveredAt) =>
        new(requestId, pharmacyId, deliveredAt);

    public void MarkSeen(DateTimeOffset? seenAt = null) => SeenAt ??= seenAt ?? DateTimeOffset.UtcNow;
}
