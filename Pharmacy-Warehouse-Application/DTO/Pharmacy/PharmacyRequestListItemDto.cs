using pharmacy_warehouse_Domain.Enums.prescriptionenums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyRequestListItemDto
{
    public Guid Id { get; init; }
    public PrescriptionRequestStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public DateTimeOffset DeliveredAt { get; init; }
    public DateTimeOffset? SeenAt { get; init; }
    public bool HasPrescriptionImage { get; init; }
    public bool HasWrittenNote { get; init; }
}
