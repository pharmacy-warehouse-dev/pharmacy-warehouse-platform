using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    /// <summary>
    /// One warehouse's actual inventory item, as synced from the
    /// warehouse's own system by the Local Agent. Everything that
    /// belongs to the warehouse lives here: the barcode the warehouse
    /// puts on the drug (required), its synced Arabic/English name,
    /// quantity, expiry, price and the item discount.
    /// Warehouse items have no relation to the platform's own Drug
    /// catalogue: they are the warehouse's drugs, synced by barcode.
    /// The barcode is the item's identity inside its warehouse, so it
    /// is also the sync identity: updates match on it.
    /// Unique in EF: (WarehouseId, Barcode). The same barcode at two
    /// different warehouses is two different items.
    /// </summary>
    public sealed class WarehouseItem
    {
        private WarehouseItem()
        {
        }

        private WarehouseItem(
            Guid warehouseId,
            string barcode,
            string nameAr,
            string? nameEn,
            string? description,
            string? unitName,
            decimal quantityOnHand,
            DateOnly? expiryDate,
            decimal listPrice,
            decimal discountPercentage,
            Guid? lastSyncLogId,
            DateTimeOffset? sourceUpdatedAt)
        {
            if (warehouseId == Guid.Empty)
                throw new ArgumentException("Warehouse id is required.", nameof(warehouseId));

            Id = Guid.NewGuid();
            WarehouseId = warehouseId;
            Barcode = ValidateRequired(barcode, 64, nameof(barcode));
            Status = WarehouseItemStatus.Active;
            CreatedAt = DateTime.UtcNow;

            ApplyValues(
                nameAr,
                nameEn,
                description,
                unitName,
                quantityOnHand,
                expiryDate,
                listPrice,
                discountPercentage,
                lastSyncLogId,
                sourceUpdatedAt);
        }

        public Guid Id { get; private set; }

        public Guid WarehouseId { get; private set; }

        public Warehouse Warehouse { get; private set; } = null!;

        // The name as synced from the warehouse system. Always stored,
        // matched or not, so the item is searchable either way.
        public string NameAr { get; private set; } = null!;

        public string? NameEn { get; private set; }

        public string NormalizedNameAr { get; private set; } = null!;

        public string NormalizedNameEn { get; private set; } = string.Empty;

        public string? Description { get; private set; }

        // Required. The barcode belongs to the warehouse: it is the
        // code the warehouse itself puts on the drug, so the same
        // product can carry a different barcode at another warehouse.
        // It is the sync identity within the warehouse.
        public string Barcode { get; private set; } = null!;

        public string? UnitName { get; private set; }

        public decimal QuantityOnHand { get; private set; }

        public DateOnly? ExpiryDate { get; private set; }

        public decimal ListPrice { get; private set; }

        // The item's own discount only. Payment methods and their
        // discounts (cash tiers, credit 15/30/45/60) belong to the
        // warehouse, not to the item, so they are not stored here.
        public decimal DiscountPercentage { get; private set; }

        public WarehouseItemStatus Status { get; private set; }

        public Guid? LastSyncLogId { get; private set; }

        public SyncLog? LastSyncLog { get; private set; }

        public DateTimeOffset? LastSyncedAt { get; private set; }

        // When the row last changed inside the warehouse system, if sent.
        public DateTimeOffset? SourceUpdatedAt { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; private set; }

        public static WarehouseItem CreateFromSync(
            Guid warehouseId,
            string barcode,
            string nameAr,
            decimal quantityOnHand,
            decimal listPrice,
            decimal discountPercentage,
            string? nameEn = null,
            string? description = null,
            string? unitName = null,
            DateOnly? expiryDate = null,
            Guid? syncLogId = null,
            DateTimeOffset? sourceUpdatedAt = null)
            => new(
                warehouseId,
                barcode,
                nameAr,
                nameEn,
                description,
                unitName,
                quantityOnHand,
                expiryDate,
                listPrice,
                discountPercentage,
                syncLogId,
                sourceUpdatedAt);

        // One sync update for an existing item. Also reactivates an item
        // that had disappeared from the warehouse system and came back.
        public void ApplySyncUpdate(
            string barcode,
            string nameAr,
            decimal quantityOnHand,
            decimal listPrice,
            decimal discountPercentage,
            bool isAvailableInSource = true,
            string? nameEn = null,
            string? description = null,
            string? unitName = null,
            DateOnly? expiryDate = null,
            Guid? syncLogId = null,
            DateTimeOffset? sourceUpdatedAt = null)
        {
            Barcode = ValidateRequired(barcode, 64, nameof(barcode));

            ApplyValues(
                nameAr,
                nameEn,
                description,
                unitName,
                quantityOnHand,
                expiryDate,
                listPrice,
                discountPercentage,
                syncLogId,
                sourceUpdatedAt);

            Status = isAvailableInSource
                ? WarehouseItemStatus.Active
                : WarehouseItemStatus.Inactive;

            UpdatedAt = DateTime.UtcNow;
        }

        // The item was present before and is missing from a full sync.
        // It is not hard-deleted, so order history keeps its reference.
        public void MarkMissingFromFullSync(Guid? syncLogId = null)
        {
            Status = WarehouseItemStatus.DeletedFromSource;
            QuantityOnHand = 0;
            LastSyncLogId = syncLogId ?? LastSyncLogId;
            LastSyncedAt = DateTimeOffset.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }
        // Manual edit from the warehouse portal. Only price, discount,
        // quantity and availability change; identity (barcode, name)
        // stays as synced, and LastSyncedAt is untouched because this
        // is not a sync. The next sync overwrites these values.
        public void UpdateManual(
            decimal listPrice,
            decimal discountPercentage,
            decimal quantityOnHand,
            bool isAvailable)
        {
            if (Status == WarehouseItemStatus.DeletedFromSource)
                throw new InvalidOperationException(
                    "An item deleted from the warehouse system cannot be edited manually.");

            if (quantityOnHand < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(quantityOnHand), "Quantity cannot be negative.");

            if (listPrice < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(listPrice), "List price cannot be negative.");

            ValidateDiscount(discountPercentage, nameof(discountPercentage));

            ListPrice = listPrice;
            DiscountPercentage = discountPercentage;
            QuantityOnHand = quantityOnHand;
            Status = isAvailable
                ? WarehouseItemStatus.Active
                : WarehouseItemStatus.Inactive;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            if (Status == WarehouseItemStatus.Active)
                Status = WarehouseItemStatus.Inactive;

            UpdatedAt = DateTime.UtcNow;
        }

        // Back to Active. An item deleted from the warehouse system
        // stays deleted; only the next sync can bring it back.
        public void Activate()
        {
            if (Status == WarehouseItemStatus.Inactive)
                Status = WarehouseItemStatus.Active;

            UpdatedAt = DateTime.UtcNow;
        }
        // Barcode search: exact match, because a scanned barcode is
        // an identity, not a fuzzy term.
        public bool MatchesBarcode(string? barcode)
            => !string.IsNullOrWhiteSpace(barcode)
                && Barcode.Equals(barcode.Trim(), StringComparison.OrdinalIgnoreCase);

        // Name search on the synced name.
        public bool MatchesSearchTerm(string? term)
        {
            var normalized = ActiveIngredient.Normalize(term);

            return normalized.Length > 0
                && (NormalizedNameAr.Contains(normalized)
                    || NormalizedNameEn.Contains(normalized));
        }

        // Net price after the item discount only. Any payment-method
        // discount is applied at warehouse level, outside this entity.
        public decimal GetNetUnitPrice()
            => Math.Round(
                ListPrice * (1m - DiscountPercentage / 100m),
                2,
                MidpointRounding.AwayFromZero);

        public bool IsExpired(DateOnly today)
            => ExpiryDate is not null && ExpiryDate.Value < today;

        public bool HasSufficientQuantity(decimal requestedQuantity)
        {
            if (requestedQuantity <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(requestedQuantity),
                    "Requested quantity must be greater than zero.");

            return Status == WarehouseItemStatus.Active
                && QuantityOnHand >= requestedQuantity;
        }

        // What a pharmacist may see and order. Warehouse-level facts
        // (search visibility, agent connection) are passed in, because
        // they belong to the warehouse/connection, not to the item.
        public bool IsVisibleToPharmacies(
            bool warehouseSearchVisible,
            bool warehouseConnectionOnline,
            DateOnly today)
            => Status == WarehouseItemStatus.Active
                && warehouseSearchVisible
                && warehouseConnectionOnline
                && QuantityOnHand > 0
                && !IsExpired(today);

        // Real-time re-check before order confirmation: the price and
        // quantity the pharmacist saw must still hold.
        public bool MatchesPriceAndQuantity(
            decimal expectedNetUnitPrice,
            decimal requestedQuantity,
            DateOnly today)
            => GetNetUnitPrice() == expectedNetUnitPrice
                && HasSufficientQuantity(requestedQuantity)
                && !IsExpired(today);

        private void ApplyValues(
            string nameAr,
            string? nameEn,
            string? description,
            string? unitName,
            decimal quantityOnHand,
            DateOnly? expiryDate,
            decimal listPrice,
            decimal discountPercentage,
            Guid? syncLogId,
            DateTimeOffset? sourceUpdatedAt)
        {
            if (quantityOnHand < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(quantityOnHand),
                    "Quantity cannot be negative.");

            if (listPrice < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(listPrice),
                    "List price cannot be negative.");

            ValidateDiscount(discountPercentage, nameof(discountPercentage));

            NameAr = ValidateRequired(nameAr, 300, nameof(nameAr));
            NameEn = NormalizeOptional(nameEn, 300, nameof(nameEn));
            NormalizedNameAr = ActiveIngredient.Normalize(NameAr);
            NormalizedNameEn = ActiveIngredient.Normalize(NameEn);
            Description = NormalizeOptional(description, 4000, nameof(description));
            UnitName = NormalizeOptional(unitName, 64, nameof(unitName));
            QuantityOnHand = quantityOnHand;
            ExpiryDate = expiryDate;
            ListPrice = listPrice;
            DiscountPercentage = discountPercentage;
            LastSyncLogId = syncLogId ?? LastSyncLogId;
            SourceUpdatedAt = sourceUpdatedAt ?? SourceUpdatedAt;
            LastSyncedAt = DateTimeOffset.UtcNow;
        }

        private static void ValidateDiscount(decimal discount, string paramName)
        {
            if (discount < 0 || discount > 100)
                throw new ArgumentOutOfRangeException(
                    paramName,
                    "Discount percentage must be between 0 and 100.");
        }

        private static string ValidateRequired(string value, int maxLength, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value is required.", paramName);

            var trimmed = value.Trim();

            if (trimmed.Length > maxLength)
                throw new ArgumentException(
                    $"Value cannot exceed {maxLength} characters.",
                    paramName);

            return trimmed;
        }

        private static string? NormalizeOptional(string? value, int maxLength, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var trimmed = value.Trim();

            if (trimmed.Length > maxLength)
                throw new ArgumentException(
                    $"Value cannot exceed {maxLength} characters.",
                    paramName);

            return trimmed;
        }
    }
}
