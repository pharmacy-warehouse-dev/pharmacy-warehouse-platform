using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public  class RefreshTokenRequestDto
    {
        public string RefreshToken { get; init; } = string.Empty;
    }
}
