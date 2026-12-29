using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminPharmacyBranchListItemDto
{
    public Guid Id { get; init; }
    public Guid ParentPharmacyId { get; init; }
    public string ParentPharmacyName { get; init; }
    public string Name { get; init; }
    public string Governorate { get; init; }
    public string DistrictOrMarkaz { get; init; }
    public ApprovalState ApprovalStatus { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}
