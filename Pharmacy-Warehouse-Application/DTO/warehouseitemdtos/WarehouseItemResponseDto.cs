using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.warehouseitemdtos
{
    public sealed class WarehouseItemResponseDto
    {
        public Guid Id { get; init; }
        public Guid WarehouseId { get; init; }
        public string Barcode { get; init; } = string.Empty;
        public string NameAr { get; init; } = string.Empty;
        public string? NameEn { get; init; }
        public string? Description { get; init; }
        public string? UnitName { get; init; }
        public decimal QuantityOnHand { get; init; }
        public DateOnly? ExpiryDate { get; init; }
        public decimal ListPrice { get; init; }
        public decimal DiscountPercentage { get; init; }
        public decimal NetPrice { get; init; }
        public WarehouseItemStatus Status { get; init; }
        public bool IsAvailable { get; init; }

        // Last time this item was synced from the warehouse system.
        public DateTimeOffset? LastSyncedAt { get; init; }
        public DateTimeOffset? SourceUpdatedAt { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }

}
