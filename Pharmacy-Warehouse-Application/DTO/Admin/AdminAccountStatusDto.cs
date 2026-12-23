using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminAccountStatusDto
{
    public Guid Id { get; init; }
    public bool IsActiveUser { get; init; }
    public ApprovalState ApprovalStatus { get; init; }
    public string? DeactivationReason { get; init; }
}
