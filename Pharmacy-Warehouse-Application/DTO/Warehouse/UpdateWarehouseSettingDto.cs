using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{
    // Full-replace PUT: every field is required, so an omitted
    // field is a 400, never a silent false/zero.
    public   class UpdateWarehouseSettingsDto
    {
        [Required]
        public bool? SearchVisible { get; init; }

        [Required]
        public bool? CanReceiveOrders { get; init; }

        [Required]
        public bool? CreditPurchaseEnabled { get; init; }

        [Required]
        [Range(typeof(decimal), "0", "100")]
        public decimal? CommissionPercentage { get; init; }

        [Required]
        [Range(typeof(decimal), "0", "9999999999999999")]
        public decimal? MinOrderAmount { get; init; }
    }
}
