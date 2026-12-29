using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.warehouspricing
{
    public sealed class UpdateWarehousePricingDto
    {
        [Range(1, 12)]
        public int CashTier { get; init; }

        // Null means the warehouse does not offer that credit term.
        [Range(typeof(decimal), "0", "100")]
        public decimal? Credit15DiscountPercentage { get; init; }

        [Range(typeof(decimal), "0", "100")]
        public decimal? Credit30DiscountPercentage { get; init; }

        [Range(typeof(decimal), "0", "100")]
        public decimal? Credit45DiscountPercentage { get; init; }

        [Range(typeof(decimal), "0", "100")]
        public decimal? Credit60DiscountPercentage { get; init; }
    }
}
