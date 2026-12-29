
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.drugs
{
    public sealed class DrugListQuery
    {
        // Matches Arabic/English name, active ingredient or barcode.
        [StringLength(300)]
        public string? Search { get; init; }

        public bool? IsActive { get; init; }

        [Range(1, int.MaxValue)]
        public int PageNumber { get; init; } = 1;

        [Range(1, 100)]
        public int PageSize { get; init; } = 20;
    }
}
