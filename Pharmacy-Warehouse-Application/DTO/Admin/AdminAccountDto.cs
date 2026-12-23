using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminAccountDto
{
    public ResponseUserDto User { get; init; } = new();
    public AdminRole Role { get; init; }
}
