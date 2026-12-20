using pharmacy_warehouse_Domain.Enums.prescription;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest
{
    public sealed class PrescriptionRequestDetailsDto
    {
        public Guid Id { get; init; }
        public PrescriptionRequestStatus Status { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? ExpiredAt { get; init; }
        public DateTime ExpiresAt { get; init; }

        public string? PrescriptionImagePath { get; init; }
        public string? WrittenNote { get; init; }

        public int OffersCount { get; init; }

        public IReadOnlyList<PrescriptionOfferAvailabilitySummaryDto>
            OffersByAvailability
        { get; init; }
            = Array.Empty<PrescriptionOfferAvailabilitySummaryDto>();

        public IReadOnlyList<PrescriptionOfferSummaryDto> Offers { get; init; }
            = Array.Empty<PrescriptionOfferSummaryDto>();
    }
}
