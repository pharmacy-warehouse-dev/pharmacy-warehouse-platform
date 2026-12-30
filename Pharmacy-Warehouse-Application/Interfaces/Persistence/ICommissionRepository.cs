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
    public interface ICommissionRepository
    {
        Task<CommissionRecord?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default);
        Task AddAsync(CommissionRecord record, CancellationToken ct = default);
        Task<IReadOnlyList<Order>> GetCompletedOrdersWithoutCommissionAsync(CancellationToken ct = default);
        Task<PagedResponse<CommissionRecord>> ListAsync(CommissionListQuery query, CancellationToken ct = default);
    }
}
