using pharmacy_warehouse_Domain.Enums.returnenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{

    // One commission record per completed order. The rate is a snapshot
    // taken when the record is created, so later admin changes to the
    // warehouse percentage never rewrite history. Approved returns
    // recalculate this same record; a second record is never created.
    public sealed class CommissionRecord
    {
        private CommissionRecord() { }

        public CommissionRecord(Guid orderId, Guid warehouseId, decimal orderAmount,
            decimal discountAmount, decimal returnAmount, decimal commissionRateSnapshot)
        {
            if (orderId == Guid.Empty) throw new ArgumentException("Order id is required.", nameof(orderId));
            if (warehouseId == Guid.Empty) throw new ArgumentException("Warehouse id is required.", nameof(warehouseId));
            if (commissionRateSnapshot is < 0 or > 100)
                throw new ArgumentOutOfRangeException(nameof(commissionRateSnapshot), "Commission rate must be between 0 and 100.");

            Id = Guid.NewGuid();
            OrderId = orderId;
            WarehouseId = warehouseId;
            CommissionRateSnapshot = commissionRateSnapshot;
            Status = CommissionStatus.Pending;
            CreatedAt = DateTime.UtcNow;
            Recalculate(orderAmount, discountAmount, returnAmount);
        }

        public Guid Id { get; private set; }
        public Guid OrderId { get; private set; }
        public Order Order { get; private set; } = null!;
        public Guid WarehouseId { get; private set; }
        public Warehouse Warehouse { get; private set; } = null!;
        public decimal OrderAmount { get; private set; }
        public decimal DiscountAmount { get; private set; }
        public decimal ReturnAmount { get; private set; }
        public decimal NetAmount { get; private set; }
        public decimal CommissionRateSnapshot { get; private set; }
        public decimal CommissionAmount { get; private set; }
        public CommissionStatus Status { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public void Recalculate(decimal orderAmount, decimal discountAmount, decimal returnAmount)
        {
            OrderAmount = Math.Max(0, orderAmount);
            DiscountAmount = Math.Max(0, discountAmount);
            ReturnAmount = Math.Max(0, returnAmount);
            NetAmount = Math.Max(0, OrderAmount - DiscountAmount - ReturnAmount);
            CommissionAmount = Math.Round(NetAmount * CommissionRateSnapshot / 100m, 2);
            UpdatedAt = DateTime.UtcNow;
        }
    }

}