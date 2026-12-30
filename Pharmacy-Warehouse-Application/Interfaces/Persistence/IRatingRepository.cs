using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    public interface IRatingRepository
    {
        Task<Order?> GetOrderAsync(Guid orderId, CancellationToken ct = default);
        Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken ct = default);
        Task AddAsync(WarehouseRating rating, CancellationToken ct = default);
        Task<(PagedResponse<WarehouseRating> Page, int Total, decimal AvgDelivery, decimal AvgAccuracy, decimal AvgPrice)>
            ListForWarehouseAsync(Guid warehouseId, RatingListQuery query, CancellationToken ct = default);
    }
}
