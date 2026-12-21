using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class OfferItemDto
{
    [Required, StringLength(300)]
    public string Name { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? Price { get; init; }

    public bool IsAvailable { get; init; }
}
