using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_Domain.Models
{
    public class Admin : User
    {
        private Admin()
        {
        }

        public Admin(
            string email,
            string phoneNumber,
            string firstName,
            string lastName,
            AdminRole role)
            : base(
                email,
                phoneNumber,
                firstName,
                lastName,
                UserType.Admin)
        {
            ChangeRole(role);
        }

        public AdminRole Role { get; private set; }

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
