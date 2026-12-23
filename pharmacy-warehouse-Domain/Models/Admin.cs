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
            IsActiveUser = false;
        }

        public AdminRole Role { get; private set; }

        public Guid? ReviewedByAdminId { get; private set; }

        public string? RejectionReason { get; private set; }

        public string? DeactivationReason { get; private set; }

        public Admin? ReviewedByAdmin { get; private set; }

        public void Approve(Guid reviewedByAdminId)
        {
            EnsureReviewer(reviewedByAdminId);

            if (ApprovalStatus != ApprovalState.Pending)
                throw new InvalidOperationException("Only pending admins can be approved.");

            ApproveRegistration();
            if (!IsActiveUser)
                base.Activate();

            ReviewedByAdminId = reviewedByAdminId;
            RejectionReason = null;
        }

        public void Reject(Guid reviewedByAdminId, string reason)
        {
            EnsureReviewer(reviewedByAdminId);

            if (ApprovalStatus != ApprovalState.Pending)
                throw new InvalidOperationException("Only pending admins can be rejected.");

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Rejection reason is required.", nameof(reason));

            var normalizedReason = reason.Trim();
            if (normalizedReason.Length > 1000)
                throw new ArgumentException("Rejection reason cannot exceed 1000 characters.", nameof(reason));

            RejectRegistration();
            if (IsActiveUser)
                base.Deactivate();

            ReviewedByAdminId = reviewedByAdminId;
            RejectionReason = normalizedReason;
        }

        public void Resubmit(AdminRole role)
        {
            ChangeRole(role);

            ResubmitRegistration(isActiveUser: false);
            ReviewedByAdminId = null;
            RejectionReason = null;
            DeactivationReason = null;
        }

        public void Deactivate(string reason)
        {
            if (ApprovalStatus != ApprovalState.Approved)
                throw new InvalidOperationException("Only approved admin accounts can be deactivated.");

            if (!IsActiveUser)
                throw new InvalidOperationException("Admin account is already inactive.");

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Deactivation reason is required.", nameof(reason));

            var normalizedReason = reason.Trim();
            if (normalizedReason.Length > 1000)
                throw new ArgumentException("Deactivation reason cannot exceed 1000 characters.", nameof(reason));

            base.Deactivate();
            DeactivationReason = normalizedReason;
            ConcurrencyStamp = Guid.NewGuid().ToString();
        }

        public void Reactivate()
        {
            if (ApprovalStatus != ApprovalState.Approved)
                throw new InvalidOperationException("Only approved admin accounts can be reactivated.");

            if (IsActiveUser)
                throw new InvalidOperationException("Admin account is already active.");
            DeactivationReason=null;
            base.Activate();
            ConcurrencyStamp = Guid.NewGuid().ToString();
        }

        public void ChangeRole(AdminRole role)
        {
            if (!Enum.IsDefined(role))
                throw new ArgumentException(
                    "Invalid admin role.",
                    nameof(role));

            Role = role;
            ConcurrencyStamp = Guid.NewGuid().ToString();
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

        private void EnsureReviewer(Guid reviewedByAdminId)
        {
            if (reviewedByAdminId == Guid.Empty)
                throw new ArgumentException("Reviewer admin id is required.", nameof(reviewedByAdminId));

            if (reviewedByAdminId == Id)
                throw new InvalidOperationException("An admin cannot review their own account.");
        }
    }
}
