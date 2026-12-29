using pharmacy_warehouse_Domain.Enums.orderenums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.pharmacy_searchdtos
{
    public sealed class PharmacySearchQuery
    {
        // Search text matched against the item Arabic/English name.
        // Required unless Barcode is supplied.
        [StringLength(300)]
        public string? Q { get; init; }

        [StringLength(64)]
        public string? Barcode { get; init; }

        public PaymentTerm PaymentTerm { get; init; } = PaymentTerm.Cash;

        public PharmacySearchOrdering Ordering { get; init; }
            = PharmacySearchOrdering.HighestDiscount;

        [Range(1, int.MaxValue)]
        public int PageNumber { get; init; } = 1;

        [Range(1, 100)]
        public int PageSize { get; init; } = 20;
    }
}
