using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class UpdateCreditEligibilityDto
{
    [Required]
    public bool? CreditEligible { get; init; }
}
