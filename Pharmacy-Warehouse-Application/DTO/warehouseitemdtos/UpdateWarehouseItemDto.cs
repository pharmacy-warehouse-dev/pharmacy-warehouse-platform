using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.warehouseitemdtos
{
    // Manual portal edit: only these four fields may change.
    // All four are required: this is a full-replace PUT, so an
    // omitted field is a 400, never a silent zero/false.
    public sealed class UpdateWarehouseItemDto
    {
        [Required]
        [Range(typeof(decimal), "0", "999999999")]
        public decimal? ListPrice { get; init; }

        [Required]
        [Range(typeof(decimal), "0", "100")]
        public decimal? DiscountPercentage { get; init; }

        [Required]
        [Range(typeof(decimal), "0", "999999999")]
        public decimal? QuantityOnHand { get; init; }

        [Required]
        public bool? IsAvailable { get; init; }
    }
}
