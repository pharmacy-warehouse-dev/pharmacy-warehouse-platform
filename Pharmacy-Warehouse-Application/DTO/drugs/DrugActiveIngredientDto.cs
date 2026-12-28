using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.drugs
{
    public sealed class DrugActiveIngredientDto
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string? Note { get; init; }
    }
}
