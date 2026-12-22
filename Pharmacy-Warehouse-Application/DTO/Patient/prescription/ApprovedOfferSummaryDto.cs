using pharmacy_warehouse_Domain.Enums.prescriptionenums;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescription;

public sealed class ApprovedOfferSummaryDto
{
    public Guid OfferId { get; init; }
    public string PharmacyName { get; init; } = string.Empty;
    public OfferAvailability Availability { get; init; }
    public decimal? TotalPrice { get; init; }
}
