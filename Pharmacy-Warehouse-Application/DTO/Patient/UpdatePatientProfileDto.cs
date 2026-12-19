using System.ComponentModel.DataAnnotations;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.DTO.Patient
{
    public class UpdatePatientProfileDto
    {
        [Required]
        public UpdateUserProfileDto User { get; init; } = new();

        [Phone, StringLength(32)]
        public string? WhatsappPhone { get; init; }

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
