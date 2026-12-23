using Microsoft.AspNetCore.Identity;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_Domain.Models
{
    public class User : IdentityUser<Guid>
    {
        protected User()
        {
        }

        protected User(
            string email,
            string phoneNumber,
            string firstName,
            string lastName,
            UserType accountType)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                throw new ArgumentException(
                    "Phone number is required.",
                    nameof(phoneNumber));

            if (string.IsNullOrWhiteSpace(firstName))
                throw new ArgumentException(
                    "First name is required.",
                    nameof(firstName));

            if (string.IsNullOrWhiteSpace(lastName))
                throw new ArgumentException(
                    "Last name is required.",
                    nameof(lastName));
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException(
                    "Email is required.",
                    nameof(email));

            Email = email.Trim();
            UserName = Email;
            PhoneNumber = phoneNumber.Trim();
            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            AccountType = accountType;
            ApprovalStatus = accountType == UserType.Patient
                ? ApprovalState.Approved
                : ApprovalState.Pending;

            IsActiveUser = true;
            CreatedAt = DateTime.UtcNow;
        }
        public int PublicId { get; private set; }
        public string FirstName { get; private set; } = null!;

        public string LastName { get; private set; } = null!;

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; protected set; }
        public DateTime? ReviewedAt { get; private set; }

        public UserType AccountType { get; private set; }

        public ApprovalState ApprovalStatus { get; private set; }

        public bool IsActiveUser { get; protected set; } = true;

 

        public void Activate()
        {
            if (IsActiveUser)
                throw new InvalidOperationException(
                    "User is already active.");

            IsActiveUser = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            if (!IsActiveUser)
                throw new InvalidOperationException(
                    "User is already inactive.");

            IsActiveUser = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void ChangeName(
            string firstName,
            string lastName)
        {
            if (string.IsNullOrWhiteSpace(firstName))
                throw new ArgumentException(
                    "First name is required.",
                    nameof(firstName));

            if (string.IsNullOrWhiteSpace(lastName))
                throw new ArgumentException(
                    "Last name is required.",
                    nameof(lastName));

            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            UpdatedAt = DateTime.UtcNow;
        }
        public void ChangeContactInfo(string email, string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email is required.", nameof(email));

            if (string.IsNullOrWhiteSpace(phoneNumber))
                throw new ArgumentException("Phone number is required.", nameof(phoneNumber));

            Email = email.Trim();
            UserName = Email;
            PhoneNumber = phoneNumber.Trim();
            UpdatedAt = DateTime.UtcNow;
        }

        public void ChangeAccountType(UserType accountType)
        {
            if (accountType == UserType.Admin)
                throw new InvalidOperationException(
                    "Admin account type cannot be assigned through a normal user operation.");

            AccountType = accountType;
            ApprovalStatus = accountType == UserType.Patient
                ? ApprovalState.Approved
                : ApprovalState.Pending;
            UpdatedAt = DateTime.UtcNow;
        }

        public void ApproveRegistration()
        {
            EnsureApprovalRequiredAccount();

            if (ApprovalStatus != ApprovalState.Pending)
                throw new InvalidOperationException(
                    "Only pending registrations can be approved.");

            ApprovalStatus = ApprovalState.Approved;
            ReviewedAt = DateTime.UtcNow;
            ConcurrencyStamp = Guid.NewGuid().ToString();
            UpdatedAt = DateTime.UtcNow;
        }

        public void RejectRegistration()
        {
            EnsureApprovalRequiredAccount();

            if (ApprovalStatus != ApprovalState.Pending)
                throw new InvalidOperationException(
                    "Only pending registrations can be rejected.");

            ApprovalStatus = ApprovalState.Rejected;
            ReviewedAt = DateTime.UtcNow;
            ConcurrencyStamp = Guid.NewGuid().ToString();
            UpdatedAt = DateTime.UtcNow;
        }

        protected void ResubmitRegistration(bool isActiveUser)
        {
            EnsureApprovalRequiredAccount();

            if (ApprovalStatus != ApprovalState.Rejected)
                throw new InvalidOperationException(
                    "Only rejected registrations can be resubmitted.");

            ApprovalStatus = ApprovalState.Pending;
            ReviewedAt = null;
            IsActiveUser = isActiveUser;
            ConcurrencyStamp = Guid.NewGuid().ToString();
            UpdatedAt = DateTime.UtcNow;
        }

        private void EnsureApprovalRequiredAccount()
        {
            if (AccountType == UserType.Patient)
                throw new InvalidOperationException(
                    "Patient registrations do not require approval.");
        }

        public bool IsAccountActive()
        {
            return IsActiveUser &&
                   ApprovalStatus == ApprovalState.Approved;
        }

        public bool IsCurrentlyLockedOut()
        {
            return LockoutEnd.HasValue &&
                   LockoutEnd.Value > DateTimeOffset.UtcNow;
        }
    }
}
