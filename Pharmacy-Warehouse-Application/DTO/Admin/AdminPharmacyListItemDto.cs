using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminPharmacyListItemDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public string Governorate { get; init; } = string.Empty;
    public ApprovalState ApprovalStatus { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}
