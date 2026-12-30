using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    // One rating per completed order, three separate 1..5 criteria plus
    // an optional comment. Ratings never affect commission.
    public sealed class WarehouseRating
    {
        private WarehouseRating() { }

        public WarehouseRating(Guid orderId, Guid pharmacyId, Guid? branchId, Guid warehouseId,
            int deliverySpeed, int quantityAccuracy, int price, string? comment)
        {
            if (orderId == Guid.Empty) throw new ArgumentException("Order id is required.", nameof(orderId));
            if (pharmacyId == Guid.Empty) throw new ArgumentException("Pharmacy id is required.", nameof(pharmacyId));
            if (warehouseId == Guid.Empty) throw new ArgumentException("Warehouse id is required.", nameof(warehouseId));
            ValidateStars(deliverySpeed, nameof(deliverySpeed));
            ValidateStars(quantityAccuracy, nameof(quantityAccuracy));
            ValidateStars(price, nameof(price));

            Id = Guid.NewGuid();
            OrderId = orderId;
            PharmacyId = pharmacyId;
            BranchId = branchId;
            WarehouseId = warehouseId;
            DeliverySpeed = deliverySpeed;
            QuantityAccuracy = quantityAccuracy;
            Price = price;
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            CreatedAt = DateTime.UtcNow;
        }

        public Guid Id { get; private set; }
        public Guid OrderId { get; private set; }
        public Order Order { get; private set; } = null!;
        public Guid PharmacyId { get; private set; }
        public Pharmacy Pharmacy { get; private set; } = null!;
        public Guid? BranchId { get; private set; }
        public Guid WarehouseId { get; private set; }
        public Warehouse Warehouse { get; private set; } = null!;
        public int DeliverySpeed { get; private set; }
        public int QuantityAccuracy { get; private set; }
        public int Price { get; private set; }
        public string? Comment { get; private set; }
        public decimal AverageRating => Math.Round((DeliverySpeed + QuantityAccuracy + Price) / 3m, 2);
        public DateTime CreatedAt { get; private set; }

        private static void ValidateStars(int value, string name)
        {
            if (value is < 1 or > 5)
                throw new ArgumentOutOfRangeException(name, "Rating must be between 1 and 5.");
        }
    }
}
