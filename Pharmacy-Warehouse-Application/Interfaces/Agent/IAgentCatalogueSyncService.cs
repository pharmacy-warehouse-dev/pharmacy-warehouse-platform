using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.agentcateloguedtos;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Agent
{
    public interface IAgentCatalogueSyncService
    {
        Task<ServiceResult<CatalogueSyncResponseDto>> SyncAsync(
            ClaimsPrincipal principal,
            CatalogueSyncRequestDto request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<CatalogueSyncStatusDto>> GetSyncStatusAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken = default);
    }
}
