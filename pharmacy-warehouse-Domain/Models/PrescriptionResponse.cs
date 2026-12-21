using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{

    public sealed class PrescriptionResponse
    {
        private PrescriptionResponse()
        {
        }

        private PrescriptionResponse(
            Guid prescriptionRequestId,
            Guid pharmacyId,
            OfferAvailability availabilityStatus,
            string? details)
        {
            if (prescriptionRequestId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Prescription request id is required.",
                    nameof(prescriptionRequestId));
            }

            if (pharmacyId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Pharmacy id is required.",
                    nameof(pharmacyId));
            }

            Id = Guid.NewGuid();

            PrescriptionRequestId =
                prescriptionRequestId;

            PharmacyId = pharmacyId;

            AvailabilityStatus =
                availabilityStatus;

            Details = string.IsNullOrWhiteSpace(details)
                ? null
                : details.Trim();

            IsSelected = false;

            CreatedAt = DateTime.UtcNow;

            Status = OfferStatus.Pending;
        }

        public Guid Id
        {
            get;
            private set;
        }

        public Guid PrescriptionRequestId
        {
            get;
            private set;
        }

        public PrescriptionRequest PrescriptionRequest
        {
            get;
            private set;
        } = null!;

        public Guid PharmacyId
        {
            get;
            private set;
        }

        public Pharmacy Pharmacy
        {
            get;
            private set;
        } = null!;

        public OfferAvailability AvailabilityStatus
        {
            get;
            private set;
        }

        public decimal Price =>
            Items.Sum(x => x.TotalPrice);

        public string? Details
        {
            get;
            private set;
        }

        public bool IsSelected
        {
            get;
            private set;
        }

        public OfferStatus Status
        {
            get;
            private set;
        }

        public DateTime CreatedAt
        {
            get;
            private set;
        }

        public DateTime? UpdatedAt
        {
            get;
            private set;
        }

        public ICollection<PrescriptionResponseItem> Items
        {
            get;
            private set;
        } = new List<PrescriptionResponseItem>();

        public static PrescriptionResponse Create(
            Guid prescriptionRequestId,
            Guid pharmacyId,
            OfferAvailability availabilityStatus,
            string? details = null)
        {
            return new PrescriptionResponse(
                prescriptionRequestId,
                pharmacyId,
                availabilityStatus,
                details);
        }

        public void AddItem(
            string medicineName,
            int quantity,
            decimal? unitPrice,
            bool isAvailable)
        {
            if (IsSelected || Status != OfferStatus.Pending)
            {
                throw new InvalidOperationException(
                    "Selected responses cannot be modified.");
            }

            if (Items.Any(x =>
                x.MedicineName.Equals(
                    medicineName.Trim(),
                    StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    "The same medicine cannot be added twice.");
            }

            var item =
                PrescriptionResponseItem.Create(
                    Id,
                    medicineName,
                    quantity,
                    unitPrice,
                    isAvailable);

            Items.Add(item);

            UpdatedAt = DateTime.UtcNow;
        }

        public void ReplaceOffer(
            OfferAvailability availabilityStatus,
            string? details,
            IEnumerable<(string MedicineName, int Quantity, decimal? UnitPrice, bool IsAvailable)> items)
        {
            if (Status != OfferStatus.Pending || IsSelected)
                throw new InvalidOperationException("Only pending offers can be edited.");

            AvailabilityStatus = availabilityStatus;
            Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim();
            Items.Clear();

            foreach (var item in items)
                AddItem(item.MedicineName, item.Quantity, item.UnitPrice, item.IsAvailable);

            UpdatedAt = DateTime.UtcNow;
        }

        public void Select()
        {
            if (Status == OfferStatus.Cancelled)
            {
                throw new InvalidOperationException(
                    "Cancelled responses cannot be selected.");
            }

            if (AvailabilityStatus ==
                OfferAvailability.NotAvailable)
            {
                throw new InvalidOperationException(
                    "Unavailable responses cannot be selected.");
            }

            if (Items.Count == 0)
            {
                throw new InvalidOperationException(
                    "A response must contain at least one item.");
            }

            IsSelected = true;
            Status = OfferStatus.Approved;

            UpdatedAt = DateTime.UtcNow;
        }

        public void Unselect()
        {
            if (!IsSelected)
            {
                return;
            }

            if (Status == OfferStatus.Approved)
                throw new InvalidOperationException("Approved offers cannot be unselected.");

            IsSelected = false;
            Status = OfferStatus.Pending;

            UpdatedAt = DateTime.UtcNow;
        }

        public void Cancel()
        {
            if (Status == OfferStatus.Cancelled)
            {
                return;
            }

            if (IsSelected || Status == OfferStatus.Approved)
            {
                throw new InvalidOperationException(
                    "Selected responses cannot be cancelled.");
            }

            Status = OfferStatus.Cancelled;
            UpdatedAt = DateTime.UtcNow;
        }
    }

}
