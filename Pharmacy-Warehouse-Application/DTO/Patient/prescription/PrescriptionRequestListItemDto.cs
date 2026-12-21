using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescription
{
    public sealed class PrescriptionRequestListItemDto
    {
        public Guid Id { get; init; }
        public PrescriptionRequestStatus Status { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime ExpiresAt { get; init; }
        public int OffersCount { get; init; }
        public IReadOnlyList<ApprovedOfferSummaryDto> ApprovedOffers { get; init; } = Array.Empty<ApprovedOfferSummaryDto>();
        public decimal TotalPrice { get; init; }
    }
}
