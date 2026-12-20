using pharmacy_warehouse_Domain.Enums.prescription;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest
{
    public sealed class PrescriptionOfferAvailabilitySummaryDto
    {
        public ResponseAvailability Availability { get; init; }
        public int Count { get; init; }
    }
}
