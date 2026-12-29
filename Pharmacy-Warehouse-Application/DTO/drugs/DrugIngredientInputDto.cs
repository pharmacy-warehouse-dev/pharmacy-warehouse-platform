using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.drugs
{
    public sealed class DrugIngredientInputDto
    {
        [Required, StringLength(300, MinimumLength = 1)]
        public string? Name { get; init; }

        [StringLength(1000)]
        public string? Note { get; init; }
    }
}
