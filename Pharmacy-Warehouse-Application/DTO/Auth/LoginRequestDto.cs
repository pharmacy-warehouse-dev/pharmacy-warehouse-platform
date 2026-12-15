using System.ComponentModel.DataAnnotations;
using Pharmacy_Warehouse_Application.Attributes;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "Email or Phone number is required.")]
        [StringLength(256, MinimumLength = 3, ErrorMessage = "Email or Phone number must be between 3 and 256 characters.")]
        [EmailOrPhone]
        public string EmailOrPhone { get; init; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 128 characters.")]
        public string Password { get; init; } = string.Empty;
    }
}
