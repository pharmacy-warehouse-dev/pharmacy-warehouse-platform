using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public   class UpdateUserProfileDto
    {
        [Required, StringLength(100)]
        public string FirstName { get; init; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; init; } = string.Empty;

        [Required, Phone, StringLength(32)]
        public string PhoneNumber { get; init; } = string.Empty;

        [Required,EmailAddress, StringLength(256)]
        public string Email { get; init; }= string.Empty;
    }
}
