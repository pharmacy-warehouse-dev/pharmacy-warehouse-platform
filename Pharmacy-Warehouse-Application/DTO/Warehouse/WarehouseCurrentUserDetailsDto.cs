namespace Pharmacy_Warehouse_Application.DTO.Warehouse;

public sealed class WarehouseCurrentUserDetailsDto
{
    public string Name { get; init; } = string.Empty;
    public string LicensePhoto { get; init; } = string.Empty;
    public string Governorate { get; init; } = string.Empty;
    public string Address { get; init; } = string.Empty;
    public string OwnerPhone { get; init; } = string.Empty;
    public string WhatsappPhone { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool SearchVisible { get; init; }
    public bool CanReceiveOrders { get; init; }
    public bool CreditPurchaseEnabled { get; init; }
    public decimal CommissionPercentage { get; init; }
    public decimal MinOrderAmount { get; init; }
    public string? RejectionReason { get; init; }
    public string? DeactivationReason { get; init; }
}
