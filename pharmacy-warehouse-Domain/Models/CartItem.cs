namespace pharmacy_warehouse_Domain.Models;

// One warehouse item in a cart, with the requested quantity only.
// No price or discount is stored here; pricing is calculated live
// when the cart is distributed or checked.
public sealed class CartItem
{
    private CartItem()
    {
    }

    public CartItem(Guid cartId, Guid warehouseItemId, int quantity)
    {
        if (cartId == Guid.Empty)
            throw new ArgumentException("Cart id is required.", nameof(cartId));

        if (warehouseItemId == Guid.Empty)
            throw new ArgumentException("Warehouse item id is required.", nameof(warehouseItemId));

        ValidateQuantity(quantity, nameof(quantity));

        Id = Guid.NewGuid();
        CartId = cartId;
        WarehouseItemId = warehouseItemId;
        Quantity = quantity;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public Guid CartId { get; private set; }
    public Cart Cart { get; private set; } = null!;
    public Guid WarehouseItemId { get; private set; }
    public WarehouseItem WarehouseItem { get; private set; } = null!;
    public int Quantity { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public void IncreaseQuantity(int quantity)
    {
        ValidateQuantity(quantity, nameof(quantity));

        if (quantity > int.MaxValue - Quantity)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Cart item quantity is too large.");

        Quantity += quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetQuantity(int quantity)
    {
        ValidateQuantity(quantity, nameof(quantity));

        Quantity = quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void ValidateQuantity(int quantity, string parameterName)
    {
        if (quantity < 1)
            throw new ArgumentOutOfRangeException(parameterName, "Quantity must be at least 1.");
    }
}
