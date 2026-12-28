
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.agentcateloguedtos
{
    public sealed class CatalogueSyncItemDto
    {
        // Required. The barcode belongs to the warehouse and is the
        // item's identity inside it: sync matches on it.
        [Required, StringLength(64, MinimumLength = 1)]
        public string? Barcode { get; init; }

        [Required, StringLength(300, MinimumLength = 1)]
        public string? NameAr { get; init; }

        [StringLength(300)]
        public string? NameEn { get; init; }

        [StringLength(4000)]
        public string? Description { get; init; }

        [StringLength(64)]
        public string? UnitName { get; init; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal QuantityOnHand { get; init; }

        public DateOnly? ExpiryDate { get; init; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal ListPrice { get; init; }

        // The item's own discount only. Payment-method discounts
        // belong to the warehouse, not to the item.
        [Range(typeof(decimal), "0", "100")]
        public decimal DiscountPercentage { get; init; }

        // False when the item exists in the warehouse system but is
        // not currently offered. Defaults to offered.
        public bool? IsAvailableInSource { get; init; }

        public DateTimeOffset? SourceUpdatedAt { get; init; }
    }
}
