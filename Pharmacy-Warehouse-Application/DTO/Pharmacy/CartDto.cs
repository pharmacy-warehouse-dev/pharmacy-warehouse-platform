using pharmacy_warehouse_Domain.Enums.orderenums;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

// Flat item list; grouping by warehouse comes with distribute.
// Id is null before the first item is added, when no cart row exists yet.
public sealed class CartDto
{
    public Guid? Id { get; init; }
    public Guid PharmacyId { get; init; }
    public Guid? BranchId { get; init; }
    public PaymentTerm PaymentTerm { get; init; }
    public IReadOnlyList<CartItemDto> Items { get; init; } = [];
}
