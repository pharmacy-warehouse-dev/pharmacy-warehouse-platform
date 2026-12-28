using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class DeactivatePharmacyBranchDto
{
    [Required]
    [StringLength(1000)]
    public string Reason { get; init; }
}
