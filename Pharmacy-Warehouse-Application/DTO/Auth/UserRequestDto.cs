using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{

    public class UserRequestDto
    {
        [Required, StringLength(100, MinimumLength = 3)]
        public string UserName { get; init; } = string.Empty;

        [Required,EmailAddress, StringLength(256)]
        public string Email { get; init; }= string.Empty;

        [Required, Phone, StringLength(32)]
        public string PhoneNumber { get; init; } = string.Empty;

        [Required, StringLength(100)]
        public string FirstName { get; init; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; init; } = string.Empty;

        [Required, MinLength(8)]
        public string Password { get; init; } = string.Empty;

        [Required, Compare(nameof(Password))]
        public string ConfirmPassword { get; init; } = string.Empty;
    }
}
