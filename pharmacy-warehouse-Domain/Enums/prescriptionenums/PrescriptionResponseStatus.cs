using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Enums.prescriptionenums
{
    public enum PrescriptionResponseStatus
    {
        Submitted = 1,

        PartiallyAccepted = 2,

        Accepted = 3,

        Rejected = 4,

        Withdrawn = 5
    }
    public enum ResponseAvailability
    {
        Full = 1,

        Partial = 2,

        Unavailable = 3
    }
}
