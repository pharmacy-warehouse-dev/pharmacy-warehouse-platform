using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class UpdateCartItemDto
{
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}
