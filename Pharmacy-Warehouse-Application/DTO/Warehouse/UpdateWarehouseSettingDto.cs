using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{
    public   class UpdateWarehouseSettingsDto
    {
        public bool SearchVisible { get; init; }
        public bool CanReceiveOrders { get; init; }
        public bool CreditPurchaseEnabled { get; init; }

        [Range(typeof(decimal), "0", "100")]
        public decimal CommissionPercentage { get; init; }

        [Range(typeof(decimal), "0", "9999999999999999")]
        public decimal MinOrderAmount { get; init; }
    }
}
