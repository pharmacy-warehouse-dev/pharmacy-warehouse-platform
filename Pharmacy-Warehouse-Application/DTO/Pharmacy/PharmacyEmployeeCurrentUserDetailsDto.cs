using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyEmployeeCurrentUserDetailsDto
{
    public MemberRole Role { get; init; }
    public Guid ParentPharmacyId { get; init; }
    public Guid BranchId { get; init; }
    public string? DeactivationReason { get; init; }
}
