using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.returns
{
    public interface IRatingService
    {
        Task<ServiceResult<RatingDto>> CreateAsync(Guid orderId, CreateRatingDto dto, CancellationToken ct = default);
        Task<ServiceResult<WarehouseRatingsDto>> ListForWarehouseAsync(RatingListQuery query, CancellationToken ct = default);
    }
}
