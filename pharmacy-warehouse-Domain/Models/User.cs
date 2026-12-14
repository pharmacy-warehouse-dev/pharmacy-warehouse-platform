using Microsoft.AspNetCore.Identity;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{


    public class User : IdentityUser<Guid>
    {
        private User()
        {
        }

        public User(
            Guid id,
            string userName,
            string phoneNumber,
            string firstname,
            string lastname,
            AccountType accountType)
        {
            Id = id;

            UserName = userName;
            FirstName = firstname;
            LastName = lastname;
            PhoneNumber = phoneNumber;
            AccountType = accountType;
            IsActive = true;
            CreatedAt = DateTime.UtcNow;
        }

        public string FirstName { get; private set; }= null!;

        public string LastName { get; private set; }= null!;

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; private set; }

        public AccountType AccountType { get; private set; }

        public bool IsActive { get; private set; } = true;

        public PharmacyMember? PharmacyMember { get; private set; }

        public Admin? Admin { get; private set; }

        public Patient? Patient { get; private set; }

        public Warehouse? Warehouse { get; private set; }

        public void Activate()
        {
            if (IsActive)
                throw new InvalidOperationException(
                    "user is already active.");
            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "user is already inactive.");
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void ChangeName(
            string? firstName,
            string? lastName)
        {
            FirstName = string.IsNullOrWhiteSpace(firstName)
                ? null
                : firstName.Trim();

            LastName = string.IsNullOrWhiteSpace(lastName)
                ? null
                : lastName.Trim();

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
            return IsActive;
        }

        public bool IsCurrentlyLockedOut()
        {
            return LockoutEnd.HasValue &&
                   LockoutEnd.Value > DateTimeOffset.UtcNow;
        }
    }
}
