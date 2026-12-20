using pharmacy_warehouse_Domain.Enums.prescriptionenums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyRequestDetailsDto
{
    public Guid Id { get; init; }
    public PrescriptionRequestStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public DateTimeOffset DeliveredAt { get; init; }
    public DateTimeOffset? SeenAt { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string PatientPhoneNumber { get; init; } = string.Empty;
    public string PatientGovernorate { get; init; } = string.Empty;
    public string PatientDistrict { get; init; } = string.Empty;
    public string PatientStreet { get; init; } = string.Empty;
    public string PatientLandmark { get; init; } = string.Empty;
    public double PatientLatitude { get; init; }
    public double PatientLongitude { get; init; }
    public string? WrittenNote { get; init; }
    public string? PrescriptionImageUrl { get; init; }
}
