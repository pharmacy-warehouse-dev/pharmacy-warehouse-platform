using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.drugs;
using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Admin
{

    public interface IAdminDrugService
    {
        Task<ServiceResult<PagedResponse<DrugResponseDto>>> GetDrugsAsync(
            ClaimsPrincipal principal,
            DrugListQuery query,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<DrugResponseDto>> CreateDrugAsync(
            ClaimsPrincipal principal,
            CreateDrugDto request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<DrugResponseDto>> UpdateDrugAsync(
            ClaimsPrincipal principal,
            Guid id,
            UpdateDrugDto request,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<DrugResponseDto>> DeactivateDrugAsync(
            ClaimsPrincipal principal,
            Guid id,
            CancellationToken cancellationToken = default); 
        Task<ServiceResult<DrugResponseDto>> reactivateDrugAsync(
            ClaimsPrincipal principal,
            Guid id,
            CancellationToken cancellationToken = default);
    }
}
