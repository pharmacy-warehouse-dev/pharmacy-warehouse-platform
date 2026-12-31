using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.returns
{
    public interface IReturnService
    {
        Task<ServiceResult<ReturnDto>> CreateAsync(Guid orderId, CreateReturnRequestDto dto, CancellationToken ct = default);
        Task<ServiceResult<PagedResponse<ReturnDto>>> ListForPharmacyAsync(ReturnListQuery query, CancellationToken ct = default);
        Task<ServiceResult<PagedResponse<ReturnDto>>> ListForWarehouseAsync(ReturnListQuery query, CancellationToken ct = default);
        Task<ServiceResult<ReturnDto>> ApproveAsync(Guid returnId, CancellationToken ct = default);
        Task<ServiceResult<ReturnDto>> RejectAsync(Guid returnId, RejectReturnDto dto, CancellationToken ct = default);
    }
}
