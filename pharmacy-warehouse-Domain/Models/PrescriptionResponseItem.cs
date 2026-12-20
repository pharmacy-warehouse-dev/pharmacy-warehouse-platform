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
            decimal unitPrice)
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

            Id = Guid.NewGuid();

            PrescriptionResponseId =
                prescriptionResponseId;

            MedicineName =
                medicineName.Trim();

            Quantity = quantity;

            UnitPrice = unitPrice;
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

        public decimal UnitPrice
        {
            get;
            private set;
        }

        public decimal TotalPrice =>
            Quantity * UnitPrice;

        internal static PrescriptionResponseItem Create(
            Guid prescriptionResponseId,
            string medicineName,
            int quantity,
            decimal unitPrice)
        {
            return new PrescriptionResponseItem(
                prescriptionResponseId,
                medicineName,
                quantity,
                unitPrice);
        }

        internal void Update(
            string medicineName,
            int quantity,
            decimal unitPrice)
        {
            if (string.IsNullOrWhiteSpace(medicineName))
            {
                throw new ArgumentException(
                    "Medicine name is required.",
                    nameof(medicineName));
            }

            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantity));
            }

            if (unitPrice < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(unitPrice));
            }

            MedicineName =
                medicineName.Trim();

            Quantity = quantity;

            UnitPrice = unitPrice;
        }
    }

}
