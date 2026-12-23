using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminPharmacyDetailDto
{
    public ResponseUserDto User { get; init; } = new();
    public PharmacyCurrentUserDetailsDto Pharmacy { get; init; } = new();
}
