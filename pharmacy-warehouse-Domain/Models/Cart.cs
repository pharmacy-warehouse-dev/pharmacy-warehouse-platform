using pharmacy_warehouse_Domain.Enums.orderenums;

namespace pharmacy_warehouse_Domain.Models;

// One active cart per owner: the pharmacy itself (BranchId null, used
// by the pharmacy admin) or one branch (used by its employees).
// Items store only the warehouse item reference and quantity; prices
// are calculated live at distribute/check time, never snapshotted.
public sealed class Cart
{
    private Cart()
    {
    }

    public Cart(Guid pharmacyId, Guid? branchId)
    {
        if (pharmacyId == Guid.Empty)
            throw new ArgumentException("Pharmacy id is required.", nameof(pharmacyId));

        if (branchId == Guid.Empty)
            throw new ArgumentException("Branch id cannot be empty.", nameof(branchId));

        Id = Guid.NewGuid();
        PharmacyId = pharmacyId;
        BranchId = branchId;
        PaymentTerm = PaymentTerm.Cash;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public Guid PharmacyId { get; private set; }
    public Pharmacy Pharmacy { get; private set; } = null!;
    public Guid? BranchId { get; private set; }
    public PharmacyBranch? Branch { get; private set; }
    public PaymentTerm PaymentTerm { get; private set; }
    public ICollection<CartItem> Items { get; private set; } = new List<CartItem>();
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public void SetPaymentTerm(PaymentTerm paymentTerm)
    {
        if (!Enum.IsDefined(paymentTerm))
            throw new ArgumentOutOfRangeException(nameof(paymentTerm), "Payment term is not valid.");

        PaymentTerm = paymentTerm;
        Touch();
    }

    public void Touch()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
