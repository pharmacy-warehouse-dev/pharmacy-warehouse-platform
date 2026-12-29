using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Enums.agentcatelogueenums
{
    public enum SyncTrigger
    {
        Initial = 1,
        IncrementalUpdate = 2,
        Manual = 3,
        OrderInjection = 4,
        Retry = 5
    }
}
