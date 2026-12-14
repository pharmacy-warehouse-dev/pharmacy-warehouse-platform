using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy
{
    public class CreatePharamactDto
    {
        [Required]
        public CreatePharmacyMemberDto Owner { get; init; } = new();

        [Required]
        [StringLength(200, MinimumLength = 2)]
        public string Name { get; init; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(30)]
        public string OwnerPhone { get; init; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(30)]
        public string PurchasingManagerPhone { get; init; } = string.Empty;

        [Required]
        [Phone]
        [StringLength(30)]
        public string WhatsappNumber { get; init; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Governorate { get; init; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string DistrictOrMarkaz { get; init; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Street { get; init; } = string.Empty;

        [Required]
        [Range(-90, 90)]
        public double? Latitude { get; init; }

        [Required]
        [Range(-180, 180)]
        public double? Longitude { get; init; }

        [Required]
        [StringLength(500)]
        public string LicensePhoto { get; init; } = string.Empty;
    }
}
