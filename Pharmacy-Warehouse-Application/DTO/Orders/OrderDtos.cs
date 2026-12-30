using System.ComponentModel.DataAnnotations;
using pharmacy_warehouse_Domain.Enums.orderenums;

namespace Pharmacy_Warehouse_Application.DTO.Orders;

// Required body for creating orders from the cart. ExpectedTotal is
// the total the pharmacist saw at check time; when sent and the live
// total differs, creation stops with 409 and the difference instead
// of creating orders at a silently different price.
public sealed class CreateOrdersRequestDto
{
    [Required]
    public PaymentTerm? PaymentTerm { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? ExpectedTotal { get; init; }
}

public sealed class CreateOrdersResultDto
{
    public IReadOnlyList<OrderSummaryDto> Orders { get; init; }
    public IReadOnlyList<StoppedOrderGroupDto> StoppedGroups { get; init; }
}

public sealed class StoppedOrderGroupDto
{
    public Guid WarehouseId { get; init; }
    public string WarehouseName { get; init; }
    public decimal AmountBelowMinimum { get; init; }
    public IReadOnlyList<string> Reasons { get; init; }
}

public sealed class OrderSummaryDto
{
    public Guid Id { get; init; }
    public string OrderNumber { get; init; }
    public Guid PharmacyId { get; init; }
    public Guid? BranchId { get; init; }
    public Guid WarehouseId { get; init; }
    public string WarehouseName { get; init; }
    public OrderStatus Status { get; init; }
    public PaymentTerm PaymentTerm { get; init; }
    public decimal Subtotal { get; init; }
    public decimal DiscountTotal { get; init; }
    public decimal Total { get; init; }
    public bool HasPendingModification { get; init; }
    public DateTime PlacedAt { get; init; }
    public IReadOnlyList<OrderItemDto> Items { get; init; }
}

public sealed class OrderItemDto
{
    public Guid Id { get; init; }
    public Guid WarehouseItemId { get; init; }
    public string Barcode { get; init; }
    public string NameAr { get; init; }
    public string? NameEn { get; init; }
    public int Quantity { get; init; }
    public int? ProposedQuantity { get; init; }
    public decimal ListUnitPrice { get; init; }
    public decimal DiscountPercentage { get; init; }
    public decimal NetUnitPrice { get; init; }
    public decimal LineTotal { get; init; }
}
