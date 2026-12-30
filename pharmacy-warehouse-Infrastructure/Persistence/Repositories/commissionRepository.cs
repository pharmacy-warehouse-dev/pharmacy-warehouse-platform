using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.returnenum;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public class commissionRepository : ICommissionRepository
    {
        private readonly ApplicationDbContext _db;
        public commissionRepository(ApplicationDbContext db) => _db = db;
        public Task<CommissionRecord?> GetByOrderIdAsync(Guid orderId, CancellationToken ct = default)
        => _db.CommissionRecords.Include(c => c.Order).Include(c => c.Warehouse)
            .FirstOrDefaultAsync(c => c.OrderId == orderId, ct);

        public async Task AddAsync(CommissionRecord record, CancellationToken ct = default)
            => await _db.CommissionRecords.AddAsync(record, ct);

        public Task<List<Order>> GetCompletedOrdersWithoutCommissionAsync(CancellationToken ct = default)
            => _db.Orders.Include(o => o.Warehouse)
                .Where(o => o.Status == OrderStatus.Completed &&
                            !_db.CommissionRecords.Any(c => c.OrderId == o.Id))
                .ToListAsync(ct);

        async Task<IReadOnlyList<Order>> ICommissionRepository.GetCompletedOrdersWithoutCommissionAsync(CancellationToken ct)
            => await GetCompletedOrdersWithoutCommissionAsync(ct);

        public async Task<PagedResponse<CommissionRecord>> ListAsync(CommissionListQuery query, CancellationToken ct = default)
        {
            var q = _db.CommissionRecords.AsNoTracking()
                .Include(c => c.Order).Include(c => c.Warehouse).AsQueryable();
            if (query.WarehouseId is Guid w) q = q.Where(c => c.WarehouseId == w);
            if (query.OrderId is Guid o) q = q.Where(c => c.OrderId == o);
            if (query.Status is CommissionStatus s) q = q.Where(c => c.Status == s);
            if (query.DateFrom is DateTime from) q = q.Where(c => c.CreatedAt >= from);
            if (query.DateTo is DateTime to) q = q.Where(c => c.CreatedAt < to.AddDays(1));

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(c => c.CreatedAt)
                .Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
            return Page(items, query.PageNumber, query.PageSize, total);
        }
        private static PagedResponse<T> Page<T>(List<T> items, int pageNumber, int pageSize, int total)
               => new() { Items = items, PageNumber = pageNumber, PageSize = pageSize, TotalCount = total };
    }
}
