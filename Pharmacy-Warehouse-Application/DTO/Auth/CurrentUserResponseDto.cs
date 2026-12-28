using System.Text.Json.Serialization;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Patient;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.Warehouse;

namespace Pharmacy_Warehouse_Application.DTO.Auth;

public sealed class CurrentUserResponseDto
{
    public ResponseUserDto User { get; init; } = new();

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PatientCurrentUserDetailsDto? Patient { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PharmacyCurrentUserDetailsDto? Pharmacy { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PharmacyEmployeeCurrentUserDetailsDto? PharmacyEmployee { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public WarehouseCurrentUserDetailsDto? Warehouse { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AdminCurrentUserDetailsDto? Admin { get; set; }
}
