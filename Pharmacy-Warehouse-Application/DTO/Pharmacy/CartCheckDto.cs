using pharmacy_warehouse_Domain.Enums.orderenums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

using System.ComponentModel.DataAnnotations;

// Required body for distribute/check. The term is saved on the cart
// so the order step uses the same term that was checked.
public sealed class CartPaymentTermRequestDto
{
    [Required]
    public PaymentTerm? PaymentTerm { get; init; }
}

// The cart grouped by warehouse with live prices. Returned by both
// distribute (after assignment) and check (as-is). Totals sum the
// available lines only; a line with any issue is not counted.
public sealed class CartCheckDto
{
    public Guid? Id { get; init; }
    public Guid PharmacyId { get; init; }
    public Guid? BranchId { get; init; }
    public PaymentTerm PaymentTerm { get; init; }
    public bool IsReady { get; init; }
    public decimal TotalNetAmount { get; init; }
    public IReadOnlyList<CartWarehouseGroupDto> Warehouses { get; init; }
    public IReadOnlyList<CartIssueDto> Issues { get; init; }
}

public sealed class CartWarehouseGroupDto
{
    public Guid WarehouseId { get; init; }
    public string WarehouseName { get; init; }
    public decimal MinOrderAmount { get; init; }
    public decimal TotalNetAmount { get; init; }
    public bool MeetsMinimum { get; init; }
    public decimal AmountBelowMinimum { get; init; }
    public string? MinimumSuggestion { get; init; }
    public IReadOnlyList<CartCheckedItemDto> Items { get; init; }
}

public sealed class CartCheckedItemDto
{
    public Guid Id { get; init; }
    public Guid WarehouseItemId { get; init; }
    public string Barcode { get; init; }
    public string NameAr { get; init; }
    public string? NameEn { get; init; }
    public int Quantity { get; init; }
    public decimal AvailableQuantity { get; init; }
    public decimal ListPrice { get; init; }

    // Warehouse payment-term (tier) discount only.
    public decimal DiscountPercentage { get; init; }
    public decimal NetUnitPrice { get; init; }
    public decimal LineNetTotal { get; init; }
    public DateOnly? ExpiryDate { get; init; }
    public bool IsAvailable { get; init; }
    public IReadOnlyList<string> Issues { get; init; }
}

public sealed class CartIssueDto
{
    public Guid? CartItemId { get; init; }
    public Guid? WarehouseId { get; init; }
    public string Code { get; init; }
    public string Message { get; init; }
}
