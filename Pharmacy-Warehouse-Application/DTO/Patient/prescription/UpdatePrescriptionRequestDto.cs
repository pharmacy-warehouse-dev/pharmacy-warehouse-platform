using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescription;

public sealed class UpdatePrescriptionRequestDto
{
    public IFormFile? PrescriptionImage { get; init; }

    [StringLength(4000, ErrorMessage = "Written note cannot exceed 4000 characters.")]
    public string? WrittenNote { get; init; }
}
