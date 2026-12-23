using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.admin_warehouse
{

    public interface IAdminWarehouseService
    {
        Task<ServiceResult<PagedResponse<AdminWarehouseListItemDto>>> GetAllAsync(
            AdminWarehouseListQuery query,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminWarehouseDetailsDto>> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminWarehouseDetailsDto>> CreateAsync(
            CreateWarehouseDto dto,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<AdminWarehouseDetailsDto>> ApproveAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> RejectAsync(
            Guid id,
            RejectAccountDto dto,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> DeactivateAsync(
                      Guid id,
                      RejectAccountDto dto,
                      CancellationToken cancellationToken = default);

        Task<ServiceResult<bool>> ReactivateAsync(
            Guid id,
            CancellationToken cancellationToken = default);
    }
}