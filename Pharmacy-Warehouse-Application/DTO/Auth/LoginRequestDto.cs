using Pharmacy_Warehouse_Application.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public class LoginRequestDto
    {
        [Required, StringLength(256, MinimumLength = 3)]
        [EmailOrPhone]
        public string Identifier { get; init; } = string.Empty;

        [Required, StringLength(128, MinimumLength = 8)]
        public string Password { get; init; } = string.Empty;
    }
}
