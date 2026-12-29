using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.warehouseitemdtos
{
    public sealed class WarehouseItemListQuery
    {
        [Range(1, int.MaxValue)]
        public int PageNumber { get; init; } = 1;

        [Range(1, 100)]
        public int PageSize { get; init; } = 20;

        public WarehouseItemStatus? Status { get; init; }

        // Matches Arabic/English name or barcode.
        [StringLength(300)]
        public string? Search { get; init; }
    }
}
