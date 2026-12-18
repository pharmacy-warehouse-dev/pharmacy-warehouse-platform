using System.Security.Claims;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Agent;

namespace Pharmacy_Warehouse_Application.Services.Interfaces;

 
    public interface IAgentHeartbeatService
    {
        Task<ServiceResult<AgentConnectionStatusDto>> ReceiveAsync(
            ClaimsPrincipal principal,
            HeartbeatRequestDto request,
            CancellationToken cancellationToken = default);
    }
