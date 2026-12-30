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
    public interface ICommissionService
    {
        // Called when an order completes and when a return is approved.
        // Creates the single record for the order if missing, otherwise
        // recalculates it from approved returns. Caller commits.
        Task EnsureForCompletedOrderAsync(Guid orderId, CancellationToken ct = default);
        Task<ServiceResult<PagedResponse<CommissionDto>>> ListAsync(CommissionListQuery query, CancellationToken ct = default);
        Task<ServiceResult<PagedResponse<CommissionDto>>> ListForWarehouseAsync(CommissionListQuery query, CancellationToken ct = default);
    }
}
