using pharmacy_warehouse_Domain.Enums.prescription;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest
{
    public sealed class PrescriptionOfferSummaryDto
    {
        public Guid Id { get; init; }
        public Guid PharmacyId { get; init; }
        public string PharmacyName { get; init; } = string.Empty;
        public ResponseAvailability Availability { get; init; }
        public decimal Price { get; init; }
        public bool IsSelected { get; init; }
        public DateTime CreatedAt { get; init; }
        public string? Details { get; init; }
    }
}
