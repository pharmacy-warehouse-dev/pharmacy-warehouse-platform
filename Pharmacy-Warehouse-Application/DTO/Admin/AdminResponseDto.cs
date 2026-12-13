using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Admin
{
    public sealed class AdminResponseDto
    {
        public Guid UserId { get; init; }
        public AdminRole Role { get; init; }
        public ResponseUserDto User { get; init; } = new();
    }
}
