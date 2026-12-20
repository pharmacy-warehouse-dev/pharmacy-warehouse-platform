
using pharmacy_warehouse_Domain.Enums.deviceplatform;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.notifications
{

    public sealed class RegisterDeviceTokenDto
    {
        [Required]
        [MaxLength(4096)]
        public string Token { get; init; } = string.Empty;
        [Required]
        public DevicePlatform Platform { get; set; }

    }
}
