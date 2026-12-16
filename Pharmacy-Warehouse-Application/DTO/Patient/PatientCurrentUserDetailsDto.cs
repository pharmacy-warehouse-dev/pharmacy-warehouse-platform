using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.DTO.Patient;

public sealed class PatientCurrentUserDetailsDto
{
    public string WhatsappPhone { get; init; } = string.Empty;
    public string Governorate { get; init; } = string.Empty;
    public string District { get; init; } = string.Empty;
    public string Street { get; init; } = string.Empty;
    public string Landmark { get; init; } = string.Empty;
    public GeoPointDto Location { get; init; } = new();
}
