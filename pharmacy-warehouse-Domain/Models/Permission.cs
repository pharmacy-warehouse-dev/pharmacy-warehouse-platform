using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class Permission : BaseEntity
    {
        private Permission()
        {
        }

        public Permission(
            Guid id,
            string code,
            string name,
            string? description = null)
        {
            if (id == Guid.Empty)
                throw new ArgumentException(
                    "Permission id is required.",
                    nameof(id));

            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException(
                    "Permission code is required.",
                    nameof(code));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Permission name is required.",
                    nameof(name));

            Id = id;
            Code = code.Trim();
            Name = name.Trim();
            Description = string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim();

            IsActive = true;
        }

        public Guid Id { get; private set; }

        /// <summary>
        /// Stable key used in authorization checks.
        /// Example: order.confirm
        /// </summary>
        public string Code { get; private set; } = null!;

        public string Name { get; private set; } = null!;

        public string? Description { get; private set; }

        public bool IsActive { get; private set; } = true;

        public ICollection<RolePermission> RolePermissions { get; private set; }
            = new List<RolePermission>();

        public void Activate()
        {
            IsActive = true;
            MarkAsUpdated();
        }

        public void Deactivate()
        {
            IsActive = false;
            MarkAsUpdated();
        }
    }

}
