using System.ComponentModel.DataAnnotations;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class CreateOfferDto
{
    public OfferAvailability Availability { get; init; }
    public List<OfferItemDto> Items { get; init; } = [];
    public decimal? TotalPrice { get; init; }

    [StringLength(4000)]
    public string? Note { get; init; }
}
