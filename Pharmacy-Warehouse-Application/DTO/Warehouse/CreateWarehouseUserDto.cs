using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{
    public class CreateWarehouseUserDto
    {
        [EmailAddress, StringLength(256)]
        public string? Email { get; init; }

        [Required, Phone, StringLength(32)]
        public string PhoneNumber { get; init; } = string.Empty;

        [Required, StringLength(100)]
        public string FirstName { get; init; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; init; } = string.Empty;
    }
}
