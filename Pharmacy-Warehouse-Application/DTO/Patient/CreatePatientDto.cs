using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient
{
    public sealed class CreatePatientDto
    {
        [Required]
        public UserRequestDto User { get; init; } = new();

        [Required,Phone, StringLength(32)]
        public string WhatsappPhone { get; init; }=string.Empty;

        [Required, StringLength(100)]
        public string Governorate { get; init; } = string.Empty;

        [Required, StringLength(150)]
        public string District { get; init; } = string.Empty;

        [Required, StringLength(300)]
        public string Street { get; init; } = string.Empty;

        [Required, StringLength(200)]
        public string Landmark { get; init; } = string.Empty;

        [Required]
        public GeoPointDto Location { get; init; } = new();
    }

    

  
}
