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
            ResponseAvailability availabilityStatus,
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

            Status = PrescriptionResponseStatus.Submitted;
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

        public ResponseAvailability AvailabilityStatus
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

        public PrescriptionResponseStatus Status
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
            ResponseAvailability availabilityStatus,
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
            decimal unitPrice)
        {
            if (IsSelected ||
                Status == PrescriptionResponseStatus.Withdrawn)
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
                    unitPrice);

            Items.Add(item);

            UpdatedAt = DateTime.UtcNow;
        }

        public void Select()
        {
            if (Status == PrescriptionResponseStatus.Withdrawn)
            {
                throw new InvalidOperationException(
                    "Cancelled responses cannot be selected.");
            }

            if (AvailabilityStatus ==
                ResponseAvailability.Unavailable)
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

            UpdatedAt = DateTime.UtcNow;
        }

        public void Unselect()
        {
            if (!IsSelected)
            {
                return;
            }

            IsSelected = false;

            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateDetails(
            ResponseAvailability availabilityStatus,
            string? details)
        {
            if (IsSelected ||
                Status == PrescriptionResponseStatus.Withdrawn)
            {
                throw new InvalidOperationException(
                    "Selected responses cannot be modified.");
            }

            AvailabilityStatus =
                availabilityStatus;

            Details = string.IsNullOrWhiteSpace(details)
                ? null
                : details.Trim();

            UpdatedAt = DateTime.UtcNow;
        }

        public void Cancel()
        {
            if (Status == PrescriptionResponseStatus.Withdrawn)
            {
                return;
            }

            if (IsSelected)
            {
                throw new InvalidOperationException(
                    "Selected responses cannot be cancelled.");
            }

            Status = PrescriptionResponseStatus.Withdrawn;
            UpdatedAt = DateTime.UtcNow;
        }
    }

}
