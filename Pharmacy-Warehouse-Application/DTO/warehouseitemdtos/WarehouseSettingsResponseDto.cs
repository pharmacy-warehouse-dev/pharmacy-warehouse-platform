using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.warehouseitemdtos
{
    public sealed class WarehouseSettingsResponseDto
    {
        public Guid WarehouseId { get; init; }
        public bool SearchVisible { get; init; }
        public bool CanReceiveOrders { get; init; }
        public bool CreditPurchaseEnabled { get; init; }
        public decimal CommissionPercentage { get; init; }
        public decimal MinOrderAmount { get; init; }
    }
}
