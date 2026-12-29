using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.warehouseitemdtos
{
    // Manual portal edit: only these four fields may change.
    public sealed class UpdateWarehouseItemDto
    {
        [Range(typeof(decimal), "0", "999999999")]
        public decimal ListPrice { get; init; }

        [Range(typeof(decimal), "0", "100")]
        public decimal DiscountPercentage { get; init; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal QuantityOnHand { get; init; }

        public bool IsAvailable { get; init; }
    }
}
