using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.admin_warehouse
{
    public interface IAdminWarehouseControlService
    {
        Task<ServiceResult<WarehouseSettingsResponseDto>> UpdateSettingsAsync(
            ClaimsPrincipal principal,
            Guid warehouseId,
            UpdateWarehouseSettingsDto request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<WarehouseServiceAreaDetailsDto>> GetServiceAreaAsync(
            ClaimsPrincipal principal,
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<WarehouseServiceAreaDetailsDto>> CreateServiceAreaAsync(
            ClaimsPrincipal principal,
            Guid warehouseId,
            UpsertWarehouseServiceAreaDto request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<WarehouseServiceAreaDetailsDto>> UpdateServiceAreaAsync(
            ClaimsPrincipal principal,
            Guid warehouseId,
            UpsertWarehouseServiceAreaDto request,
            CancellationToken cancellationToken = default);
    }
}
