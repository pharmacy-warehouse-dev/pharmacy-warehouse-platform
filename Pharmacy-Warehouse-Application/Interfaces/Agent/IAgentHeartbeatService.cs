using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Agent;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Agent
{
    public interface IAgentHeartbeatService
    {
        Task<ServiceResult<AgentConnectionStatusDto>> ReceiveAsync(
            ClaimsPrincipal principal,
            HeartbeatRequestDto request,
            CancellationToken cancellationToken = default);
    }
}
