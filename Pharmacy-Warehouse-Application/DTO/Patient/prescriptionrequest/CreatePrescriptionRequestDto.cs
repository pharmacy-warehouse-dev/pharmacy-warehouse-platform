using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest
{

    public sealed class CreatePrescriptionRequestDto
    {
        public IFormFile? PrescriptionImage { get; init; }

        [StringLength(
            4000,
            ErrorMessage = "Written note cannot exceed 4000 characters.")]
        public string? WrittenNote { get; init; }
    }
}
