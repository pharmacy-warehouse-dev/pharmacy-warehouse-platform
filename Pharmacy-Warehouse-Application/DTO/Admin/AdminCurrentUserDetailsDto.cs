using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminCurrentUserDetailsDto
{
    public AdminRole Role { get; init; }
    public Guid? ReviewedByAdminId { get; init; }
    public string? RejectionReason { get; init; }
    public string? DeactivationReason { get; init; }
    public DateTime? ReviewedAt { get; init; }
}
