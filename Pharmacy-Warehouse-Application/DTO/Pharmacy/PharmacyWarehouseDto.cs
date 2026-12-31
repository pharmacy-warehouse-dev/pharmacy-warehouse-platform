namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyWarehouseDto
{
    public Guid Id { get; init; }
    public string Name { get; init; }
    public string Governorate { get; init; }
    public decimal MinOrderAmount { get; init; }
    public bool CanReceiveOrders { get; init; }
    public bool CreditPurchaseEnabled { get; init; }
    public bool CreditAvailable { get; init; }
}
