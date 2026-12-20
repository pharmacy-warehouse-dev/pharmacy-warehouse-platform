
using pharmacy_warehouse_Domain.Enums.prescription;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest
{
    public sealed class PrescriptionRequestCreatedDto
    {
        public Guid Id { get; init; }

        public PrescriptionRequestStatus Status { get; init; }

        public DateTime CreatedAt { get; init; }

        public DateTime? ExpiredAt { get; init; }

        public DateTime ExpiresAt { get; init; }
    }
}
