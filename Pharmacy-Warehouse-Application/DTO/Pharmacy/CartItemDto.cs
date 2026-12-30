namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class CartItemDto
{
    public Guid Id { get; init; }
    public Guid WarehouseItemId { get; init; }
    public Guid WarehouseId { get; init; }
    public string WarehouseName { get; init; }
    public string Barcode { get; init; }
    public string NameAr { get; init; }
    public string? NameEn { get; init; }
    public int Quantity { get; init; }

    // Display only; the charged price is calculated live later.
    public decimal ListPrice { get; init; }
    public DateOnly? ExpiryDate { get; init; }
}
