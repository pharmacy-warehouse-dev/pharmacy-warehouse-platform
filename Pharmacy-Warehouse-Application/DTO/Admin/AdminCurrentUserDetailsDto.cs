using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminCurrentUserDetailsDto
{
    public AdminRole Role { get; init; }
}
