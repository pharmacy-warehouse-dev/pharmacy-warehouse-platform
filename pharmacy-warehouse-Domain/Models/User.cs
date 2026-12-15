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
            string userName,
            string email,
            string phoneNumber,
            string firstName,
            string lastName,
            AccountType accountType)
        {
            if (string.IsNullOrWhiteSpace(userName))
                throw new ArgumentException(
                    "Username is required.",
                    nameof(userName));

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
            UserName = userName.Trim();
            PhoneNumber = phoneNumber.Trim();
            FirstName = firstName.Trim();
            LastName = lastName.Trim();
            AccountType = accountType;

            IsActiveUser = true;
            CreatedAt = DateTime.UtcNow;
        }
        public static User Create(
            string userName,
            string email,
            string phoneNumber,
            string firstName,
            string lastName,
            AccountType accountType)
        {
            return new User(
                userName,
                email,
                phoneNumber,
                firstName,
                lastName,
                accountType);
        }

        public int PublicId { get; private set; }
        public string FirstName { get; private set; } = null!;

        public string LastName { get; private set; } = null!;

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; protected set; }

        public AccountType AccountType { get; private set; }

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

        public void ChangeAccountType(AccountType accountType)
        {
            if (accountType == AccountType.Admin)
                throw new InvalidOperationException(
                    "Admin account type cannot be assigned through a normal user operation.");

            AccountType = accountType;
            UpdatedAt = DateTime.UtcNow;
        }

        public bool IsAccountActive()
        {
            return IsActiveUser;
        }

        public bool IsCurrentlyLockedOut()
        {
            return LockoutEnd.HasValue &&
                   LockoutEnd.Value > DateTimeOffset.UtcNow;
        }
    }
}