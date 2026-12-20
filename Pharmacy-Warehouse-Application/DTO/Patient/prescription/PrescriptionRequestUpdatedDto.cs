using pharmacy_warehouse_Domain.Enums.prescriptionenums;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescription;

public sealed class PrescriptionRequestUpdatedDto
{
    public Guid Id { get; init; }
    public PrescriptionRequestStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
}
