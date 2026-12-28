using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Enums.agentcatelogueenums
{
    public enum SyncStatus
    {
        Running = 1,
        Succeeded = 2,
        PartiallySucceeded = 3,
        Failed = 4
    }
}
