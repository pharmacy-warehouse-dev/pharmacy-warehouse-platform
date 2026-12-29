using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_Domain.Models;

public sealed class PharmacyEmployee : User
{
    private PharmacyEmployee()
    {
    }

    public PharmacyEmployee(Guid parentPharmacyId, Guid branchId, string email, string phoneNumber, string firstName, string lastName)
        : base(email, phoneNumber, firstName, lastName, UserType.Pharmacy)
    {
        if (parentPharmacyId == Guid.Empty)
            throw new ArgumentException("Parent pharmacy id is required.", nameof(parentPharmacyId));

        if (branchId == Guid.Empty)
            throw new ArgumentException("Branch id is required.", nameof(branchId));

        ParentPharmacyId = parentPharmacyId;
        BranchId = branchId;
        ApproveRegistration();
    }

    public Guid ParentPharmacyId { get; private set; }
    public Pharmacy ParentPharmacy { get; private set; } = null!;
    public Guid BranchId { get; private set; }
    public PharmacyBranch Branch { get; private set; } = null!;
    public string? DeactivationReason { get; private set; }

    public void Deactivate(string reason)
    {
        if (!IsActiveUser)
            throw new InvalidOperationException("Pharmacy employee is already inactive.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Deactivation reason is required.", nameof(reason));

        var normalizedReason = reason.Trim();
        if (normalizedReason.Length > 1000)
            throw new ArgumentException("Deactivation reason cannot exceed 1000 characters.", nameof(reason));

        base.Deactivate();
        DeactivationReason = normalizedReason;
        ConcurrencyStamp = Guid.NewGuid().ToString();
        UpdatedAt = DateTime.UtcNow;
    }
}
