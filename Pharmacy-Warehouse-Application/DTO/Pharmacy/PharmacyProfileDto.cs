using Pharmacy_Warehouse_Application.DTO.shared;
using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public class PharmacyProfileDto
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Name { get; init; }

    [Required, Phone, StringLength(32)]
    public string OwnerPhone { get; init; }

    [Required, Phone, StringLength(32)]
    public string PurchasingManagerPhone { get; init; }

    [Required, Phone, StringLength(32)]
    public string WhatsappPhone { get; init; }

    [Required, StringLength(100)]
    public string Governorate { get; init; }

    [Required, StringLength(150)]
    public string DistrictOrMarkaz { get; init; }

    [Required, StringLength(300)]
    public string Street { get; init; }

    [Required, StringLength(2048)]
    public string LicensePhoto { get; init; }

    [Required]
    public GeoPointDto Location { get; init; }
}
