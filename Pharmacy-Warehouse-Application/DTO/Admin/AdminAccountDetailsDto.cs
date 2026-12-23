using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminAccountDetailsDto
{
    public ResponseUserDto User { get; init; } = new();
    public AdminRole Role { get; init; }
    public Guid? ReviewedByAdminId { get; init; }
    public string? RejectionReason { get; init; }
    public string? DeactivationReason { get; init; }
    public DateTime? ReviewedAt { get; init; }
}
