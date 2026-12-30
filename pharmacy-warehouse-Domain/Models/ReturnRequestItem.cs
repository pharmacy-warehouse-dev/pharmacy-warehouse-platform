using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public sealed class ReturnRequestItem
    {
        private ReturnRequestItem() { }

        public ReturnRequestItem(Guid returnRequestId, Guid orderItemId, int quantity, decimal unitPrice)
        {
            if (returnRequestId == Guid.Empty) throw new ArgumentException("Return request id is required.", nameof(returnRequestId));
            if (orderItemId == Guid.Empty) throw new ArgumentException("Order item id is required.", nameof(orderItemId));
            if (quantity < 1) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");
            if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");

            Id = Guid.NewGuid();
            ReturnRequestId = returnRequestId;
            OrderItemId = orderItemId;
            Quantity = quantity;
            // Snapshot of the order line net unit price (after discount).
            UnitPrice = unitPrice;
            LineTotal = Math.Round(unitPrice * quantity, 2);
            CreatedAt = DateTime.UtcNow;
        }

        public Guid Id { get; private set; }
        public Guid ReturnRequestId { get; private set; }
        public ReturnRequest ReturnRequest { get; private set; } = null!;
        public Guid OrderItemId { get; private set; }
        public OrderItem OrderItem { get; private set; } = null!;
        public int Quantity { get; private set; }
        public decimal UnitPrice { get; private set; }
        public decimal LineTotal { get; private set; }
        public DateTime CreatedAt { get; private set; }
    }
}
