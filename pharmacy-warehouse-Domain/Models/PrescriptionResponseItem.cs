using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class PrescriptionResponseItem
    {
        private PrescriptionResponseItem()
        {
        }

        private PrescriptionResponseItem(
            Guid prescriptionResponseId,
            string medicineName,
            int quantity,
            decimal? unitPrice,
            bool isAvailable)
        {
            if (prescriptionResponseId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Prescription response id is required.",
                    nameof(prescriptionResponseId));
            }

            if (string.IsNullOrWhiteSpace(medicineName))
            {
                throw new ArgumentException(
                    "Medicine name is required.",
                    nameof(medicineName));
            }

            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantity),
                    "Quantity must be greater than zero.");
            }

            if (unitPrice < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(unitPrice),
                    "Unit price cannot be negative.");
            }

            if (isAvailable && !unitPrice.HasValue)
                throw new ArgumentException("Available items must have a price.", nameof(unitPrice));

            if (!isAvailable && unitPrice.HasValue)
                throw new ArgumentException("Unavailable items cannot have a price.", nameof(unitPrice));

            Id = Guid.NewGuid();

            PrescriptionResponseId =
                prescriptionResponseId;

            MedicineName =
                medicineName.Trim();

            Quantity = quantity;

            UnitPrice = unitPrice;
            IsAvailable = isAvailable;
        }

        public Guid Id
        {
            get;
            private set;
        }

        public Guid PrescriptionResponseId
        {
            get;
            private set;
        }

        public PrescriptionResponse PrescriptionResponse
        {
            get;
            private set;
        } = null!;

        public string MedicineName
        {
            get;
            private set;
        } = string.Empty;

        public int Quantity
        {
            get;
            private set;
        }

        public decimal? UnitPrice
        {
            get;
            private set;
        }

        public bool IsAvailable { get; private set; }

        public decimal TotalPrice => IsAvailable && UnitPrice.HasValue ? Quantity * UnitPrice.Value : 0;

        internal static PrescriptionResponseItem Create(
            Guid prescriptionResponseId,
            string medicineName,
            int quantity,
            decimal? unitPrice,
            bool isAvailable)
        {
            return new PrescriptionResponseItem(
                prescriptionResponseId,
                medicineName,
                quantity,
                unitPrice,
                isAvailable);
        }

    }

}
