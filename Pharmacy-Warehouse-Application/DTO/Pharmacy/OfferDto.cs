using pharmacy_warehouse_Domain.Enums.prescriptionenums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class OfferDto
{
    public Guid Id { get; init; }
    public Guid PharmacyId { get; init; }
    public string PharmacyName { get; init; } = string.Empty;
    public OfferAvailability Availability { get; init; }
    public List<OfferItemDto> Items { get; init; } = [];
    public decimal? TotalPrice { get; init; }
    public OfferStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
}
