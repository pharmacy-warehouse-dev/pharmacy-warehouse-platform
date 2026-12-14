using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy
{

    public   class CreatePharamactDto
    {
        [Required]
        public UserRequestDto User { get; init; } = new();

        [Required, StringLength(200, MinimumLength = 2)]
        public string Name { get; init; } = string.Empty;

        [Required, Phone, StringLength(32)]
        public string OwnerPhone { get; init; } = string.Empty;

        [Required, Phone, StringLength(32)]
        public string PurchasingManagerPhone { get; init; } = string.Empty;

        [Required, Phone, StringLength(32)]
        public string WhatsappNumber { get; init; } = string.Empty;

        [Required, StringLength(100)]
        public string Governorate { get; init; } = string.Empty;

        [Required, StringLength(150)]
        public string DistrictOrMarkaz { get; init; } = string.Empty;

        [Required, StringLength(300)]
        public string Street { get; init; } = string.Empty;

        [Required, StringLength(2048)]
        public string LicensePhoto { get; init; } = string.Empty;

        public bool IsOwner { get; init; } = true;

        public Guid? ParentPharmacyId { get; init; }

        [Required]
        public GeoPointDto Location { get; init; } = new();
    }

}
