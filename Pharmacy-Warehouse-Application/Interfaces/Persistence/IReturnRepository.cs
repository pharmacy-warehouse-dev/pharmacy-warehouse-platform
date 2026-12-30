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
    public interface IReturnRepository
    {
        Task<Order?> GetOrderForReturnAsync(Guid orderId, CancellationToken ct = default);
        Task<IReadOnlyDictionary<Guid, int>> GetReservedReturnQuantitiesAsync(Guid orderId, CancellationToken ct = default);
        Task<ReturnRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task AddAsync(ReturnRequest request, CancellationToken ct = default);
        Task AddNotificationAsync(Notification notification, CancellationToken ct = default);
        Task<PagedResponse<ReturnRequest>> ListAsync(Guid? pharmacyId, Guid? branchId, Guid? warehouseId,
            ReturnListQuery query, CancellationToken ct = default);
        Task<decimal> GetApprovedReturnAmountAsync(Guid orderId, CancellationToken ct = default);
    }
}
