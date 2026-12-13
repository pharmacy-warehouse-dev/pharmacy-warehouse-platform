using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Admin
{
    public  class CreateAdminDto
    {
        [Required]
        public UserRequestDto User { get; init; } = new();

        [Required]
        public AdminRole Role { get; init; }
    }
}
