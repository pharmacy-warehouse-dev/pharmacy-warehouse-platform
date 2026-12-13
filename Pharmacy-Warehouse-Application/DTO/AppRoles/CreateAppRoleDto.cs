using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.AppRoles
{
    public   class CreateAppRoleDto
    {
        [Required, StringLength(256, MinimumLength = 2)]
        public string Name { get; init; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; init; }

        public List<Guid> PermissionIds { get; init; } = new();
    }

   
  
}
