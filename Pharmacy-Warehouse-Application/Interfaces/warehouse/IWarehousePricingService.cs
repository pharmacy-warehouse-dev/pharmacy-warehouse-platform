
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.warehouspricing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.warehouse
{
    public interface IWarehousePricingService
    {
        Task<ServiceResult<WarehousePricingDto>> GetPricingAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken = default);

        Task<ServiceResult<WarehousePricingDto>> UpdatePricingAsync(
            ClaimsPrincipal principal,
            UpdateWarehousePricingDto request,
            CancellationToken cancellationToken = default);
    }
}
