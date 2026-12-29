using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.shared;

public sealed class ReasonRequestDto
{
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; init; }
}
