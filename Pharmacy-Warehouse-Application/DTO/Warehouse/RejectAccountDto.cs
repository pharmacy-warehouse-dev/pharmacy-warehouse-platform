using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{
    public sealed class RejectAccountDto
    {
        [Required]
        [StringLength(1000, MinimumLength = 1)]
        public string Reason { get; init; } = string.Empty;
    }
}
