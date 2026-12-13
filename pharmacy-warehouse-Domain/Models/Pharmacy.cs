using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using NetTopologySuite.Geometries;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class Pharmacy : BaseEntity
    {
        private Pharmacy()
        {
        }

        public Pharmacy(
            Guid id,
            string name,
            string ownerPhone,
            string purchasingManagerPhone,
            string whatsappNumber,
            string governorate,
            string districtOrMarkaz,
            string street,
            string licensePhoto)
        {
            if (id == Guid.Empty)
                throw new ArgumentException(
                    "Pharmacy id is required.",
                    nameof(id));

            Id = id;

            UpdateRegistrationData(
                name,
                ownerPhone,
                purchasingManagerPhone,
                whatsappNumber,
                governorate,
                districtOrMarkaz,
                street,
                licensePhoto);

            ApprovalStatus = ApprovalStatus.Pending;
            IsActive = false;
        }

        public Guid Id { get; private set; }

        public string Name { get; private set; } = null!;

        public string OwnerPhone { get; private set; } = null!;

        public string PurchasingManagerPhone { get; private set; } = null!;

        public string WhatsappNumber { get; private set; } = null!;

        public string Governorate { get; private set; } = null!;

        public string DistrictOrMarkaz { get; private set; } = null!;

        public string Street { get; private set; } = null!;

        public Point? LocationPin { get; private set; }

        public string LicensePhoto { get; private set; } = null!;

        public Guid? ReviewedByAdminId { get; private set; }

        public ApprovalStatus ApprovalStatus { get; private set; }
            = ApprovalStatus.Pending;

        public string? RejectionReason { get; private set; }

        public bool IsActive { get; private set; }

        public User? ReviewedByAdmin { get; private set; }

        public ICollection<PharmacyMember> Members { get; private set; }
            = new List<PharmacyMember>();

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

            if (LocationPin is null)
                throw new InvalidOperationException(
                    "Pharmacy location is required before approval.");

            ApprovalStatus = ApprovalStatus.Approved;
            IsActive = true;
            ReviewedByAdminId = reviewedByAdminId;
            RejectionReason = null;
            MarkAsUpdated();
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
            MarkAsUpdated();
        }

        public void Reactivate()
        {
            if (ApprovalStatus != ApprovalStatus.Approved)
                throw new InvalidOperationException(
                    "Only approved pharmacies can be activated.");
            if (IsActive)
                throw new InvalidOperationException(
                    "pharmacy is already active.");

            IsActive = true;
            MarkAsUpdated();
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "pharmacy is already inactive.");
            IsActive = false;
            MarkAsUpdated();
        }

        public bool CanOperate()
        {
            return IsActive &&
                   ApprovalStatus == ApprovalStatus.Approved;
        }

        public void SetLocation(Point locationPin)
        {
            LocationPin = locationPin;
            MarkAsUpdated();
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
            WhatsappNumber = whatsappNumber.Trim();
            Governorate = governorate.Trim();
            DistrictOrMarkaz = districtOrMarkaz.Trim();
            Street = street.Trim();
            LicensePhoto = licensePhoto.Trim();

            MarkAsUpdated();
        }
    }
}
