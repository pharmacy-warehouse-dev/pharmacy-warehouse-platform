using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "Email or Phone number is required.")]
        [StringLength(256, ErrorMessage = "Email or Phone number must not exceed 256 characters.")]
        public string EmailOrPhone { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; }
    }
}
