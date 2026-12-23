using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class DeactivateAccountDto
{
    [Required]
    [StringLength(1000)]
    public string Reason { get; init; }
}
