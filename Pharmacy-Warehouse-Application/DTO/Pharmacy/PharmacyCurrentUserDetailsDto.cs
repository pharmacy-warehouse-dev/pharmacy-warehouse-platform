namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyCurrentUserDetailsDto : PharmacyProfileDto
{
    public string? RejectionReason { get; init; }
    public string? DeactivationReason { get; init; }
    public bool IsActive { get; init; }
    public bool IsOwner { get; init; }
    public Guid? ParentPharmacyId { get; init; }
    public Guid? ReviewedByAdminId { get; init; }
    public DateTime? ReviewedAt { get; init; }
}
