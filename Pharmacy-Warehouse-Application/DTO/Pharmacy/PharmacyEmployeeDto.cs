using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyEmployeeDto
{
    public Guid Id { get; init; }
    public Guid ParentPharmacyId { get; init; }
    public Guid BranchId { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    public string Email { get; init; }
    public string PhoneNumber { get; init; }
    public ApprovalState ApprovalStatus { get; init; }
    public bool IsActiveUser { get; init; }
    public string? DeactivationReason { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}
