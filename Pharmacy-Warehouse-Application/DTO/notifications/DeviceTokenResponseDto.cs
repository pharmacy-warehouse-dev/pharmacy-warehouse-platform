
using pharmacy_warehouse_Domain.Enums.deviceplatform;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.notifications
{

    public sealed class DeviceTokenResponseDto
    {
        public Guid Id { get; init; }
        public string Token { get; init; } = string.Empty;
        public DevicePlatform Platform { get; init; }
        public bool IsActive { get; init; }
        public DateTime LastUsedAt { get; init; }
    }
}
