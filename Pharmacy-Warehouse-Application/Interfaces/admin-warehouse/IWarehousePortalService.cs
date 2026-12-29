using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.DTO.warehouspricing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.admin_warehouse
{
    public interface IWarehousePortalService
    {
        Task<ServiceResult<PagedResponse<WarehouseItemResponseDto>>> GetItemsAsync(
            ClaimsPrincipal principal,
            WarehouseItemListQuery query,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<WarehouseItemResponseDto>> UpdateItemAsync(
            ClaimsPrincipal principal,
            Guid itemId,
            UpdateWarehouseItemDto request,
            CancellationToken cancellationToken = default);
   
    }
}
