using Pharmacy_Warehouse_Application.DTO.Auth;

using Pharmacy_Warehouse_Application.DTO.Auth;
using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class CreatePharmacyDto : PharmacyProfileDto
{
    [Required]
    public UserRequestDto User { get; init; } = new();
}
