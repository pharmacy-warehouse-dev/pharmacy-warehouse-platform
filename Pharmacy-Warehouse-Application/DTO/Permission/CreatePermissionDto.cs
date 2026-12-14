using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Permission
{
    public   class CreatePermissionDto
    {
        [Required, StringLength(150, MinimumLength = 2)]
        public string Code { get; init; } = string.Empty;

        [Required, StringLength(200, MinimumLength = 2)]
        public string Name { get; init; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; init; }
    }

  

 
}
