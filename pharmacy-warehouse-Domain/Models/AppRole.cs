using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class AppRole : IdentityRole<Guid>
    {
        private AppRole()
        {
        }

        public AppRole(
            string name,
            string? description = null)
            : base(name)
        {
            Description = description;
            IsActive = true;
        }

        public string? Description { get; private set; }

        public bool IsActive { get; private set; } = true;

        public ICollection<RolePermission> RolePermissions { get; private set; }
            = new List<RolePermission>();

        public void Activate()
        {
            IsActive = true;
        }

        public void Deactivate()
        {
            IsActive = false;
        }

        public void UpdateDescription(string? description)
        {
            Description = string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim();
        }
    }
}
