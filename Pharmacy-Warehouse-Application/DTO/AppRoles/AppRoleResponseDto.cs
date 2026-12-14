using Pharmacy_Warehouse_Application.DTO.Permission;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.AppRoles
{
    public   class AppRoleResponseDto
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public bool IsActive { get; init; }
        public List<PermissionResponseDto> Permissions { get; init; } = new();
    }
}
