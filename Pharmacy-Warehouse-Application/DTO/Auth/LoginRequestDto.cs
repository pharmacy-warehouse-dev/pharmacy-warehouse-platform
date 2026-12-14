using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public class LoginRequestDto
    {
        public string UserName { get; set; }=null!;
        public string Password { get; set; } = null!;
    }
}
