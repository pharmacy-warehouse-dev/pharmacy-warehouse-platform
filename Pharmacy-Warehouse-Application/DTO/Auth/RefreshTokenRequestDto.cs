using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public class RefreshTokenRequestDto
    {
        [Required(ErrorMessage = "Refresh token is required.")]
        public string RefreshToken { get; init; } = string.Empty;
    }
}
