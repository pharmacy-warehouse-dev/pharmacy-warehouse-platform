namespace pharmacy_warehouse_Domain.Models;

// One order line with name, barcode, price, and discount snapshots
// taken at confirmation. ProposedQuantity holds a warehouse quantity
// modification until the pharmacy admin approves or rejects it.
public sealed class OrderItem
{
    private OrderItem()
    {
    }

    public OrderItem(Guid orderId, Guid warehouseItemId, string barcodeSnapshot, string nameArSnapshot, string? nameEnSnapshot,
        int quantity, decimal listUnitPrice, decimal discountPercentage, decimal netUnitPrice)
    {
        if (orderId == Guid.Empty)
            throw new ArgumentException("Order id is required.", nameof(orderId));
        if (warehouseItemId == Guid.Empty)
            throw new ArgumentException("Warehouse item id is required.", nameof(warehouseItemId));
        if (string.IsNullOrWhiteSpace(barcodeSnapshot))
            throw new ArgumentException("Barcode is required.", nameof(barcodeSnapshot));
        if (string.IsNullOrWhiteSpace(nameArSnapshot))
            throw new ArgumentException("Item name is required.", nameof(nameArSnapshot));
        if (quantity < 1)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be at least 1.");
        if (listUnitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(listUnitPrice), "List unit price cannot be negative.");
        if (discountPercentage is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(discountPercentage), "Discount percentage must be between 0 and 100.");
        if (netUnitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(netUnitPrice), "Net unit price cannot be negative.");

        Id = Guid.NewGuid();
        OrderId = orderId;
        WarehouseItemId = warehouseItemId;
        BarcodeSnapshot = barcodeSnapshot.Trim();
        NameArSnapshot = nameArSnapshot.Trim();
        NameEnSnapshot = string.IsNullOrWhiteSpace(nameEnSnapshot) ? null : nameEnSnapshot.Trim();
        Quantity = quantity;
        ListUnitPrice = listUnitPrice;
        DiscountPercentage = discountPercentage;
        NetUnitPrice = netUnitPrice;
        LineTotal = Math.Round(netUnitPrice * quantity, 2);
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Order Order { get; private set; } = null!;
    public Guid WarehouseItemId { get; private set; }
    public WarehouseItem WarehouseItem { get; private set; } = null!;
    public string BarcodeSnapshot { get; private set; }
    public string NameArSnapshot { get; private set; }
    public string? NameEnSnapshot { get; private set; }
    public int Quantity { get; private set; }
    public int? ProposedQuantity { get; private set; }
    public decimal ListUnitPrice { get; private set; }
    public decimal DiscountPercentage { get; private set; }
    public decimal NetUnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public void ProposeQuantity(int proposedQuantity)
    {
        if (proposedQuantity < 1)
            throw new ArgumentOutOfRangeException(nameof(proposedQuantity), "Proposed quantity must be at least 1.");

        ProposedQuantity = proposedQuantity;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ApplyProposedQuantity()
    {
        if (ProposedQuantity is null)
            return;

        Quantity = ProposedQuantity.Value;
        ProposedQuantity = null;
        LineTotal = Math.Round(NetUnitPrice * Quantity, 2);
        UpdatedAt = DateTime.UtcNow;
    }

    public void ClearProposedQuantity()
    {
        ProposedQuantity = null;
        UpdatedAt = DateTime.UtcNow;
    }
}
