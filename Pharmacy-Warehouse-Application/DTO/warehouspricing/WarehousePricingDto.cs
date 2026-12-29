using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.warehouspricing
{
    public sealed class WarehousePricingDto
    {
        public Guid WarehouseId { get; init; }
        public int CashTier { get; init; }
        public decimal CashDiscountPercentage { get; init; }
        public decimal? Credit15DiscountPercentage { get; init; }
        public decimal? Credit30DiscountPercentage { get; init; }
        public decimal? Credit45DiscountPercentage { get; init; }
        public decimal? Credit60DiscountPercentage { get; init; }
    }
}
