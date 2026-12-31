using pharmacy_warehouse_Domain.Enums.orderenums;

namespace pharmacy_warehouse_Domain.Models;

// One order per warehouse, created from one warehouse group of a cart.
// Prices and discounts are snapshots taken at confirmation and never
// change afterwards, except when a warehouse quantity modification is
// approved by the pharmacy admin and totals are recalculated from the
// same snapshot prices.
public sealed class Order
{
    private Order()
    {
    }

    public Order(Guid pharmacyId, Guid? branchId, Guid warehouseId, PaymentTerm paymentTerm, decimal minOrderAmountSnapshot)
    {
        if (pharmacyId == Guid.Empty)
            throw new ArgumentException("Pharmacy id is required.", nameof(pharmacyId));
        if (branchId == Guid.Empty)
            throw new ArgumentException("Branch id cannot be empty.", nameof(branchId));
        if (warehouseId == Guid.Empty)
            throw new ArgumentException("Warehouse id is required.", nameof(warehouseId));
        if (!Enum.IsDefined(paymentTerm))
            throw new ArgumentOutOfRangeException(nameof(paymentTerm), "Payment term is not valid.");
        if (minOrderAmountSnapshot < 0)
            throw new ArgumentOutOfRangeException(nameof(minOrderAmountSnapshot), "Minimum order amount cannot be negative.");

        Id = Guid.NewGuid();
        PharmacyId = pharmacyId;
        BranchId = branchId;
        WarehouseId = warehouseId;
        Status = OrderStatus.New;
        PaymentTerm = paymentTerm;
        MinOrderAmountSnapshot = minOrderAmountSnapshot;
        PlacedAt = DateTime.UtcNow;
        CreatedAt = PlacedAt;
        UpdatedAt = PlacedAt;
    }

    public Guid Id { get; private set; }

    // Database sequence value; the readable order number is derived
    // from it and the placed year, e.g. ORD-2026-000123.
    public long Sequence { get; private set; }
    public string OrderNumber => $"ORD-{PlacedAt.Year}-{Sequence:D6}";

    public Guid PharmacyId { get; private set; }
    public Pharmacy Pharmacy { get; private set; } = null!;
    public Guid? BranchId { get; private set; }
    public PharmacyBranch? Branch { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Warehouse Warehouse { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public PaymentTerm PaymentTerm { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal Total { get; private set; }
    public decimal MinOrderAmountSnapshot { get; private set; }
    public bool HasPendingModification { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTime PlacedAt { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public ICollection<OrderItem> Items { get; private set; } = new List<OrderItem>();
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public void AddItem(OrderItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item.OrderId != Id)
            throw new ArgumentException("Order item belongs to another order.", nameof(item));

        Items.Add(item);
        RecalculateTotals();
    }

    public void RecalculateTotals()
    {
        Subtotal = Items.Sum(item => Math.Round(item.ListUnitPrice * item.Quantity, 2));
        Total = Items.Sum(item => item.LineTotal);
        DiscountTotal = Subtotal - Total;
        Touch();
    }

    public void Accept()
    {
        EnsureStatus(OrderStatus.New, "accept");
        if (HasPendingModification)
            throw new InvalidOperationException("Order has a pending quantity modification.");

        Status = OrderStatus.Confirmed;
        AcceptedAt = DateTime.UtcNow;
        Touch();
    }

    public void ProposeModification()
    {
        EnsureStatus(OrderStatus.New, "modify");
        if (HasPendingModification)
            throw new InvalidOperationException("Order already has a pending quantity modification.");

        HasPendingModification = true;
        Touch();
    }

    public void ApproveModification()
    {
        EnsureStatus(OrderStatus.New, "approve a modification for");
        if (!HasPendingModification)
            throw new InvalidOperationException("Order has no pending quantity modification.");

        foreach (var item in Items)
            item.ApplyProposedQuantity();

        HasPendingModification = false;
        Status = OrderStatus.Confirmed;
        AcceptedAt = DateTime.UtcNow;
        RecalculateTotals();
    }

    public void RejectModification()
    {
        EnsureStatus(OrderStatus.New, "reject a modification for");
        if (!HasPendingModification)
            throw new InvalidOperationException("Order has no pending quantity modification.");

        foreach (var item in Items)
            item.ClearProposedQuantity();

        HasPendingModification = false;
        Touch();
    }

    public void Reject(string reason)
    {
        EnsureStatus(OrderStatus.New, "reject");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Rejection reason is required.", nameof(reason));

        foreach (var item in Items)
            item.ClearProposedQuantity();

        HasPendingModification = false;
        Status = OrderStatus.Rejected;
        RejectionReason = reason.Trim();
        Touch();
    }

    public void StartProcessing()
    {
        EnsureStatus(OrderStatus.Confirmed, "start processing");
        Status = OrderStatus.Processing;
        Touch();
    }

    public void Ship()
    {
        EnsureStatus(OrderStatus.Processing, "ship");
        Status = OrderStatus.Shipped;
        Touch();
    }

    public void Complete()
    {
        EnsureStatus(OrderStatus.Shipped, "complete");
        Status = OrderStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        Touch();
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Completed or OrderStatus.Rejected or OrderStatus.Canceled)
            throw new InvalidOperationException($"Order cannot be canceled from {Status} status.");

        Status = OrderStatus.Canceled;
        Touch();
    }

    private void EnsureStatus(OrderStatus expected, string action)
    {
        if (Status != expected)
            throw new InvalidOperationException($"Order cannot {action} from {Status} status.");
    }

    private void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
