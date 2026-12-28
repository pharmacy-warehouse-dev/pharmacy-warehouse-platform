using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.drugs
{
    public sealed class DrugResponseDto
    {
        public Guid Id { get; init; }
        public string NameAr { get; init; } = string.Empty;
        public string? NameEn { get; init; }
        public string? Barcode { get; init; }
        public string? Description { get; init; }
        public decimal Quantity { get; init; }
        public DateOnly? ExpiryDate { get; init; }
        public decimal Price { get; init; }
        public decimal DiscountPercentage { get; init; }
        public decimal NetPrice { get; init; }
        public bool IsActive { get; init; }

        public IReadOnlyList<DrugActiveIngredientDto> ActiveIngredients { get; init; }
            = Array.Empty<DrugActiveIngredientDto>();

        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }
}
