using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyCurrentUserDetailsDto
{
    public string Name { get; init; } = string.Empty;
    public string OwnerPhone { get; init; } = string.Empty;
    public string PurchasingManagerPhone { get; init; } = string.Empty;
    public string WhatsappPhone { get; init; } = string.Empty;
    public string Governorate { get; init; } = string.Empty;
    public string DistrictOrMarkaz { get; init; } = string.Empty;
    public string Street { get; init; } = string.Empty;
    public string LicensePhoto { get; init; } = string.Empty;
    public GeoPointDto Location { get; init; } = new();
    public string? RejectionReason { get; init; }
    public string? DeactivationReason { get; init; }
    public bool IsActive { get; init; }
    public bool IsOwner { get; init; }
    public Guid? ParentPharmacyId { get; init; }
    public Guid? ReviewedByAdminId { get; init; }
    public DateTime? ReviewedAt { get; init; }
}
