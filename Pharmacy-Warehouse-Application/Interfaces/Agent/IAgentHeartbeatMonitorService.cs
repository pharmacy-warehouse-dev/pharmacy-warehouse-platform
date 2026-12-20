using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Agent
{
    public interface IAgentHeartbeatMonitorService
    {
        Task CheckDisconnectedAgentsAsync(
            CancellationToken cancellationToken = default);
    }
}
