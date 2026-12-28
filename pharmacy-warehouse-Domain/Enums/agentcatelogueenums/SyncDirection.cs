using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Enums.agentcatelogueenums
{
    public enum SyncDirection
    {
        Up = 1,   // Warehouse system -> platform (items, prices, quantities)
        Down = 2  // Platform -> warehouse system (draft invoice injection)
    }
}
