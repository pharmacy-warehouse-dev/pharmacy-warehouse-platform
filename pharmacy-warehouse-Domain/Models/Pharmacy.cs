using pharmacy_warehouse_Domain.Enums.UserEnums;
using NetTopologySuite.Geometries;

namespace pharmacy_warehouse_Domain.Models
{
    public class Pharmacy : User
    {
        private Pharmacy()
        {
        }

        public Pharmacy(

            string userName,
            string email,
            string phoneNumber,
            string firstName,
            string lastName,
            string name,
            string ownerPhone,
            string purchasingManagerPhone,
            string whatsappNumber,
            string governorate,
            string districtOrMarkaz,
            string street,
            string licensePhoto,
            double latitude,
            double longitude,
            bool isOwner = true,
            Guid? parentPharmacyId = null)
            : base(

                userName,
                email,
                phoneNumber,
                firstName,
                lastName,
                AccountType.Pharmacy)
        {
            if (!isOwner && parentPharmacyId is null)
                throw new ArgumentException(
                    "A branch must have a parent pharmacy.",
                    nameof(parentPharmacyId));

            if (isOwner && parentPharmacyId is not null)
                throw new ArgumentException(
                    "The owner pharmacy cannot have a parent pharmacy.",
                    nameof(parentPharmacyId));

            IsOwner = isOwner;
            ParentPharmacyId = parentPharmacyId;

            UpdateRegistrationData(
                name,
                ownerPhone,
                purchasingManagerPhone,
                whatsappNumber,
                governorate,
                districtOrMarkaz,
                street,
                licensePhoto);

            SetLocation(latitude, longitude);
            ApprovalStatus = ApprovalStatus.Pending;
            IsActive = false;
        }

        public string Name { get; private set; } = null!;

        public string OwnerPhone { get; private set; } = null!;
        public string PurchasingManagerPhone { get; private set; } = null!;

        public string WhatsappPhone { get; private set; } = null!;

        public string Governorate { get; private set; } = null!;

        public string DistrictOrMarkaz { get; private set; } = null!;

        public string Street { get; private set; } = null!;

        public Point LocationPin { get; private set; } = null!;

        public string LicensePhoto { get; private set; } = null!;

        public Guid? ReviewedByAdminId { get; private set; }

        public ApprovalStatus ApprovalStatus { get; private set; }
            = ApprovalStatus.Pending;

        public string? RejectionReason { get; private set; }

        public bool IsActive { get; private set; }

        public bool IsOwner { get; private set; }


        public Guid? ParentPharmacyId { get; private set; }

        public Pharmacy? ParentPharmacy { get; private set; }

        public ICollection<Pharmacy> Branches { get; private set; }
            = new List<Pharmacy>();

        public Admin? ReviewedByAdmin { get; private set; }

        public void SetAsBranch(Guid parentPharmacyId)
        {
            if (parentPharmacyId == Guid.Empty)
                throw new ArgumentException(
                    "Parent pharmacy id is required.",
                    nameof(parentPharmacyId));

            if (parentPharmacyId == Id)
                throw new InvalidOperationException(
                    "A pharmacy cannot be its own parent.");

            IsOwner = false;
            ParentPharmacyId = parentPharmacyId;
            UpdatedAt = DateTime.UtcNow;
        }

        public void SetAsOwner()
        {
            IsOwner = true;
            ParentPharmacyId = null;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Approve(Guid reviewedByAdminId)
        {
            if (reviewedByAdminId == Guid.Empty)
                throw new ArgumentException(
                    "Reviewer admin id is required.",
                    nameof(reviewedByAdminId));

            if (ApprovalStatus != ApprovalStatus.Pending)
                throw new InvalidOperationException(
                    "Only pending pharmacies can be approved.");

            if (string.IsNullOrWhiteSpace(LicensePhoto))
                throw new InvalidOperationException(
                    "Pharmacy license photo is required before approval.");

            ApprovalStatus = ApprovalStatus.Approved;
            IsActive = true;
            ReviewedByAdminId = reviewedByAdminId;
            RejectionReason = null;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Reject(
            Guid reviewedByAdminId,
            string reason)
        {
            if (reviewedByAdminId == Guid.Empty)
                throw new ArgumentException(
                    "Reviewer admin id is required.",
                    nameof(reviewedByAdminId));

            if (ApprovalStatus != ApprovalStatus.Pending)
                throw new InvalidOperationException(
                    "Only pending pharmacies can be rejected.");

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException(
                    "Rejection reason is required.",
                    nameof(reason));

            ApprovalStatus = ApprovalStatus.Rejected;
            IsActive = false;
            ReviewedByAdminId = reviewedByAdminId;
            RejectionReason = reason.Trim();
            UpdatedAt = DateTime.UtcNow;
        }

        public void Reactivate()
        {
            if (ApprovalStatus != ApprovalStatus.Approved)
                throw new InvalidOperationException(
                    "Only approved pharmacies can be activated.");

            if (IsActive)
                throw new InvalidOperationException(
                    "Pharmacy is already active.");

            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "Pharmacy is already inactive.");

            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public bool CanOperate()
        {
            return IsActive &&
                   ApprovalStatus == ApprovalStatus.Approved;
        }

        public void SetLocation(double latitude, double longitude)
        {
            ValidateCoordinates(latitude, longitude);
            SetLocation(new Point(longitude, latitude) { SRID = 4326 });
        }

        public void SetLocation(Point locationPin)
        {
            ArgumentNullException.ThrowIfNull(locationPin);
            if (locationPin.SRID != 4326)
                locationPin.SRID = 4326;
            ValidateCoordinates(locationPin.Y, locationPin.X);
            LocationPin = locationPin;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateRegistrationData(
            string name,
            string ownerPhone,
            string purchasingManagerPhone,
            string whatsappNumber,
            string governorate,
            string districtOrMarkaz,
            string street,
            string licensePhoto)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException(
                    "Pharmacy name is required.",
                    nameof(name));

            if (string.IsNullOrWhiteSpace(ownerPhone))
                throw new ArgumentException(
                    "Owner phone is required.",
                    nameof(ownerPhone));

            if (string.IsNullOrWhiteSpace(purchasingManagerPhone))
                throw new ArgumentException(
                    "Purchasing manager phone is required.",
                    nameof(purchasingManagerPhone));

            if (string.IsNullOrWhiteSpace(whatsappNumber))
                throw new ArgumentException(
                    "WhatsApp number is required.",
                    nameof(whatsappNumber));

            if (string.IsNullOrWhiteSpace(governorate))
                throw new ArgumentException(
                    "Governorate is required.",
                    nameof(governorate));

            if (string.IsNullOrWhiteSpace(districtOrMarkaz))
                throw new ArgumentException(
                    "District or Markaz is required.",
                    nameof(districtOrMarkaz));

            if (string.IsNullOrWhiteSpace(street))
                throw new ArgumentException(
                    "Street is required.",
                    nameof(street));

            if (string.IsNullOrWhiteSpace(licensePhoto))
                throw new ArgumentException(
                    "License photo is required.",
                    nameof(licensePhoto));

            Name = name.Trim();
            OwnerPhone = ownerPhone.Trim();
            PurchasingManagerPhone = purchasingManagerPhone.Trim();
            WhatsappPhone = whatsappNumber.Trim();
            Governorate = governorate.Trim();
            DistrictOrMarkaz = districtOrMarkaz.Trim();
            Street = street.Trim();
            LicensePhoto = licensePhoto.Trim();

            UpdatedAt = DateTime.UtcNow;
        }
        private static void ValidateCoordinates(double latitude, double longitude)
        {
            if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
                throw new ArgumentOutOfRangeException(nameof(latitude));
            if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
                throw new ArgumentOutOfRangeException(nameof(longitude));
        }
    }
}