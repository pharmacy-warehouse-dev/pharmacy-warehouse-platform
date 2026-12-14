using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.RolePermission
{
  

    public sealed class RolePermissionResponseDto
    {
        public Guid RoleId { get; init; }
        public Guid PermissionId { get; init; }
        public bool IsAllowed { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }
}
