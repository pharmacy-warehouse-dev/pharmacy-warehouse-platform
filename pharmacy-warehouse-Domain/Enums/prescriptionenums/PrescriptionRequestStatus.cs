using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Enums.prescriptionenums
{
    public enum PrescriptionRequestStatus
    {
        Open = 1,

        InReview = 2,

        PartiallyAccepted = 3,

        Completed = 4,

        Cancelled = 5,

        Expired = 6
    }
}
