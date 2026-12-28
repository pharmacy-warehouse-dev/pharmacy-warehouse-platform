using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.drugs
{
    // Platform drug data (requirements p.3). Barcode is optional
    // for platform drugs, unlike warehouse items.
    public sealed class CreateDrugDto
    {
        [Required, StringLength(300, MinimumLength = 1)]
        public string? NameAr { get; init; }

        [StringLength(300)]
        public string? NameEn { get; init; }

        [StringLength(64)]
        public string? Barcode { get; init; }

        [StringLength(4000)]
        public string? Description { get; init; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal Quantity { get; init; }

        public DateOnly? ExpiryDate { get; init; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal Price { get; init; }

        [Range(typeof(decimal), "0", "100")]
        public decimal DiscountPercentage { get; init; }

        [MaxLength(50)]
        public IReadOnlyList<DrugIngredientInputDto>? ActiveIngredients { get; init; }
    }
}
