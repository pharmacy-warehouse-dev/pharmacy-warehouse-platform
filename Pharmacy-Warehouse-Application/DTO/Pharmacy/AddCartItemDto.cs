using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class AddCartItemDto
{
    [Required]
    public Guid WarehouseItemId { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}
