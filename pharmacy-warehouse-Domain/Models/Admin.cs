using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class Admin
    {
        private Admin()
        {
        }

        public Admin(
            Guid userId,
            AdminRole role)
        {
            if (userId == Guid.Empty)
                throw new ArgumentException(
                    "User id is required.",
                    nameof(userId));

            if (!Enum.IsDefined(role))
                throw new ArgumentException(
                    "Invalid admin role.",
                    nameof(role));

            UserId = userId;
            Role = role;
        }

        public Guid UserId { get; private set; }

        public AdminRole Role { get; private set; }

        public User User { get; private set; } = null!;

        public void ChangeRole(AdminRole role)
        {
            if (!Enum.IsDefined(role))
                throw new ArgumentException(
                    "Invalid admin role.",
                    nameof(role));

            Role = role;
        }

        public bool IsSuperAdmin()
        {
            return Role == AdminRole.SuperAdmin;
        }

        public bool IsOperationsAdmin()
        {
            return Role == AdminRole.OperationsAdmin;
        }

        public bool IsSupportAdmin()
        {
            return Role == AdminRole.SupportAdmin;
        }
    }
}
