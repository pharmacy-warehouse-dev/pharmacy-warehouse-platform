using NetTopologySuite.Geometries;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_Domain.Models;

public sealed class PharmacyBranch
{
    private PharmacyBranch()
    {
    }

    public PharmacyBranch(
        Guid parentPharmacyId,
        string name,
        string ownerPhone,
        string purchasingManagerPhone,
        string whatsappPhone,
        string governorate,
        string districtOrMarkaz,
        string street,
        string licensePhoto,
        double latitude,
        double longitude)
    {
        if (parentPharmacyId == Guid.Empty)
            throw new ArgumentException("Parent pharmacy id is required.", nameof(parentPharmacyId));

        Id = Guid.NewGuid();
        ParentPharmacyId = parentPharmacyId;
        UpdateRegistrationData(
            name,
            ownerPhone,
            purchasingManagerPhone,
            whatsappPhone,
            governorate,
            districtOrMarkaz,
            street,
            licensePhoto,
            latitude,
            longitude);
        ApprovalStatus = ApprovalState.Pending;
        IsActive = false;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid ParentPharmacyId { get; private set; }
    public Pharmacy ParentPharmacy { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string OwnerPhone { get; private set; } = null!;
    public string PurchasingManagerPhone { get; private set; } = null!;
    public string WhatsappPhone { get; private set; } = null!;
    public string Governorate { get; private set; } = null!;
    public string DistrictOrMarkaz { get; private set; } = null!;
    public string Street { get; private set; } = null!;
    public Point LocationPin { get; private set; } = null!;
    public string LicensePhoto { get; private set; } = null!;
    public ApprovalState ApprovalStatus { get; private set; }
    public bool IsActive { get; private set; }
    public Guid? ReviewedByAdminId { get; private set; }
    public Admin? ReviewedByAdmin { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public string? RejectionReason { get; private set; }
    public string? DeactivationReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public void UpdateRegistrationData(
        string name,
        string ownerPhone,
        string purchasingManagerPhone,
        string whatsappPhone,
        string governorate,
        string districtOrMarkaz,
        string street,
        string licensePhoto,
        double latitude,
        double longitude)
    {
        var locationChanged = LocationPin is null ||
                              LocationPin.X != longitude ||
                              LocationPin.Y != latitude;

        Name = Required(name, "Branch name is required.", nameof(name));
        OwnerPhone = Required(ownerPhone, "Owner phone is required.", nameof(ownerPhone));
        PurchasingManagerPhone = Required(purchasingManagerPhone, "Purchasing manager phone is required.", nameof(purchasingManagerPhone));
        WhatsappPhone = Required(whatsappPhone, "WhatsApp number is required.", nameof(whatsappPhone));
        Governorate = Required(governorate, "Governorate is required.", nameof(governorate));
        DistrictOrMarkaz = Required(districtOrMarkaz, "District or Markaz is required.", nameof(districtOrMarkaz));
        Street = Required(street, "Street is required.", nameof(street));
        LicensePhoto = Required(licensePhoto, "License photo is required.", nameof(licensePhoto));
        SetLocation(latitude, longitude);

        if (locationChanged)
        {
            ApprovalStatus = ApprovalState.Pending;
            IsActive = false;
            ReviewedByAdminId = null;
            ReviewedAt = null;
            RejectionReason = null;
            DeactivationReason = null;
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void Approve(Guid reviewedByAdminId)
    {
        if (reviewedByAdminId == Guid.Empty)
            throw new ArgumentException("Reviewer admin id is required.", nameof(reviewedByAdminId));

        if (ApprovalStatus != ApprovalState.Pending)
            throw new InvalidOperationException("Only pending branches can be approved.");

        ApprovalStatus = ApprovalState.Approved;
        IsActive = true;
        ReviewedByAdminId = reviewedByAdminId;
        ReviewedAt = DateTime.UtcNow;
        RejectionReason = null;
        DeactivationReason = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reject(Guid reviewedByAdminId, string reason)
    {
        if (reviewedByAdminId == Guid.Empty)
            throw new ArgumentException("Reviewer admin id is required.", nameof(reviewedByAdminId));

        if (ApprovalStatus != ApprovalState.Pending)
            throw new InvalidOperationException("Only pending branches can be rejected.");

        RejectionReason = Required(reason, "Rejection reason is required.", nameof(reason));
        ApprovalStatus = ApprovalState.Rejected;
        IsActive = false;
        ReviewedByAdminId = reviewedByAdminId;
        ReviewedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate(string reason)
    {
        if (ApprovalStatus != ApprovalState.Approved)
            throw new InvalidOperationException("Only approved branches can be deactivated.");

        if (!IsActive)
            throw new InvalidOperationException("Branch is already inactive.");

        DeactivationReason = Required(reason, "Deactivation reason is required.", nameof(reason));
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool CanOperate() =>
        IsActive && ApprovalStatus == ApprovalState.Approved;

    private void SetLocation(double latitude, double longitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude));

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude));

        LocationPin = new Point(longitude, latitude) { SRID = 4326 };
    }

    private static string Required(string value, string message, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(message, parameterName);

        return value.Trim();
    }
}
