using System.ComponentModel.DataAnnotations;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{

    public class UserRequestDto
    {
        [Required(ErrorMessage = "UserName is required.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "UserName must be between 3 and 100 characters.")]
        public string UserName { get; init; }

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Email is not valid.")]
        [StringLength(256, ErrorMessage = "Email must not exceed 256 characters.")]
        public string Email { get; init; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Phone number is not valid.")]
        [StringLength(32, ErrorMessage = "Phone number must not exceed 32 characters.")]
        public string PhoneNumber { get; init; }

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100, ErrorMessage = "First name must not exceed 100 characters.")]
        public string FirstName { get; init; }

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100, ErrorMessage = "Last name must not exceed 100 characters.")]
        public string LastName { get; init; }
        [EnumDataType(typeof(AccountType), ErrorMessage = "Account type is invalid.")]
        public AccountType AccountType { get; init; }
        [Required(ErrorMessage = "Password is required.")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; init; }

        [Required(ErrorMessage = "Confirm password is required.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; init; }
    }
}
