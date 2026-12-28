using pharmacy_warehouse_Domain.Enums.UserEnums;
namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyBranchDto : PharmacyProfileDto
{
    public Guid Id { get; init; }
    public Guid ParentPharmacyId { get; init; }
    public ApprovalState ApprovalStatus { get; init; }
    public bool IsActive { get; init; }
    public Guid? ReviewedByAdminId { get; init; }
    public DateTime? ReviewedAt { get; init; }
    public string? RejectionReason { get; init; }
    public string? DeactivationReason { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
