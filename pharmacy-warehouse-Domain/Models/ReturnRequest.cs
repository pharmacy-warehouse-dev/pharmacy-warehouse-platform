using pharmacy_warehouse_Domain.Enums.returnenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{

    // A pharmacy return request against one completed order. It is its
    // own aggregate, separate from the order: approving it never changes
    // the order status, it only feeds the approved-returns total used by
    // commission and reports. ResponseDueAt is the warehouse response
    // deadline (48 hours); it is not a submission deadline and passing
    // it does not auto-approve the return.
    public sealed class ReturnRequest
    {
        private ReturnRequest() { }

        public ReturnRequest(Guid orderId, Guid pharmacyId, Guid? branchId, Guid warehouseId, string reason)
        {
            if (orderId == Guid.Empty) throw new ArgumentException("Order id is required.", nameof(orderId));
            if (pharmacyId == Guid.Empty) throw new ArgumentException("Pharmacy id is required.", nameof(pharmacyId));
            if (branchId == Guid.Empty) throw new ArgumentException("Branch id cannot be empty.", nameof(branchId));
            if (warehouseId == Guid.Empty) throw new ArgumentException("Warehouse id is required.", nameof(warehouseId));
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Return reason is required.", nameof(reason));

            Id = Guid.NewGuid();
            OrderId = orderId;
            PharmacyId = pharmacyId;
            BranchId = branchId;
            WarehouseId = warehouseId;
            Reason = reason.Trim();
            Status = ReturnStatus.Pending;
            CreatedAt = DateTime.UtcNow;
            ResponseDueAt = CreatedAt.AddHours(48);
            UpdatedAt = CreatedAt;
        }

        public Guid Id { get; private set; }
        public Guid OrderId { get; private set; }
        public Order Order { get; private set; } = null!;
        public Guid PharmacyId { get; private set; }
        public Pharmacy Pharmacy { get; private set; } = null!;
        public Guid? BranchId { get; private set; }
        public PharmacyBranch? Branch { get; private set; }
        public Guid WarehouseId { get; private set; }
        public Warehouse Warehouse { get; private set; } = null!;
        public string Reason { get; private set; } = string.Empty;
        public ReturnStatus Status { get; private set; }
        public decimal TotalAmount { get; private set; }
        public DateTime ResponseDueAt { get; private set; }
        public DateTime? OverdueAdminNotifiedAt { get; private set; }
        public DateTime? RespondedAt { get; private set; }
        public Guid? RespondedByWarehouseId { get; private set; }
        public string? RejectionReason { get; private set; }
        public ICollection<ReturnRequestItem> Items { get; private set; } = new List<ReturnRequestItem>();
        public DateTime CreatedAt { get; private set; }
        public DateTime UpdatedAt { get; private set; }

        public void AddItem(ReturnRequestItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item.ReturnRequestId != Id)
                throw new ArgumentException("Return item belongs to another return request.", nameof(item));
            Items.Add(item);
            TotalAmount = Items.Sum(i => i.LineTotal);
            UpdatedAt = DateTime.UtcNow;
        }

        // Set once by the overdue worker when admins are notified
        // that the 48-hour response deadline passed.
        public void MarkOverdueAdminNotified()
        {
            if (OverdueAdminNotifiedAt is not null)
                return;
            OverdueAdminNotifiedAt = DateTime.UtcNow;
            UpdatedAt = OverdueAdminNotifiedAt.Value;
        }

        public void Approve(Guid warehouseId)
        {
            EnsurePending("approve");
            Status = ReturnStatus.Approved;
            RespondedAt = DateTime.UtcNow;
            RespondedByWarehouseId = warehouseId;
            UpdatedAt = RespondedAt.Value;
        }

        public void Reject(Guid warehouseId, string reason)
        {
            EnsurePending("reject");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Rejection reason is required.", nameof(reason));
            Status = ReturnStatus.Rejected;
            RejectionReason = reason.Trim();
            RespondedAt = DateTime.UtcNow;
            RespondedByWarehouseId = warehouseId;
            UpdatedAt = RespondedAt.Value;
        }

        private void EnsurePending(string action)
        {
            if (Status != ReturnStatus.Pending)
                throw new InvalidOperationException($"Return cannot {action} from {Status} status.");
        }
    }

   
}