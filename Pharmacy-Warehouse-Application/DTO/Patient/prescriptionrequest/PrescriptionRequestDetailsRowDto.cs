
using pharmacy_warehouse_Domain.Enums.prescription;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest
{
    public sealed class PrescriptionRequestDetailsRowDto
    {
        public Guid RequestId { get; init; }

        public PrescriptionRequestStatus RequestStatus { get; init; }

        public DateTime RequestCreatedAt { get; init; }

        public DateTime? RequestExpiredAt { get; init; }

        public string? PrescriptionImagePath { get; init; }

        public string? WrittenNote { get; init; }

        public Guid? OfferId { get; init; }

        public Guid? PharmacyId { get; init; }

        public string? PharmacyName { get; init; }

        public ResponseAvailability? Availability { get; init; }

        public bool? IsSelected { get; init; }

        public DateTime? OfferCreatedAt { get; init; }

        public string? OfferDetails { get; init; }

        public decimal ItemTotal { get; init; }
    }
}
