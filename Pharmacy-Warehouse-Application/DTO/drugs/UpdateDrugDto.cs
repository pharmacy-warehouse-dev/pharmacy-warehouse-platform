using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.drugs
{
    public sealed class UpdateDrugDto
    {
        [Required, StringLength(300, MinimumLength = 1)]
        public string? NameAr { get; init; }

        [StringLength(300)]
        public string? NameEn { get; init; }

        [StringLength(64)]
        public string? Barcode { get; init; }

        [StringLength(4000)]
        public string? Description { get; init; }

     

        public DateOnly? ExpiryDate { get; init; }

        [Range(typeof(decimal), "0", "999999999")]
        public decimal Price { get; init; }

        [Range(typeof(decimal), "0", "100")]
        public decimal DiscountPercentage { get; init; }

        // Null keeps the current ingredients; a sent list replaces
        // the set, so ingredients not listed are unlinked and an
        // empty list clears them.
        [MaxLength(50)]
        public IReadOnlyList<DrugIngredientInputDto>? ActiveIngredients { get; init; }
    }
}
