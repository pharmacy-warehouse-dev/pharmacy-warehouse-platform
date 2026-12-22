using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{
    public class CreateWarehouseDto
    {
        [Required]
        public UserRequestDto User { get; init; } = new();

        [Required, StringLength(200, MinimumLength = 2)]
        public string? Name { get; init; }

        [Required]
        public IFormFile? LicensePhoto { get; init; }

        [Required, StringLength(100)]
        public string Governorate { get; init; } = string.Empty;

        [Required, StringLength(500)]
        public string Address { get; init; } = string.Empty;

        [Required, Phone, StringLength(32)]
        public string? OwnerPhone { get; init; }

        [Required, Phone, StringLength(32)]
        public string? WhatsappPhone { get; init; }

        [Required]
        public CreateWarehouseServiceAreaDto ServiceArea { get; init; } = new();
    }


}
