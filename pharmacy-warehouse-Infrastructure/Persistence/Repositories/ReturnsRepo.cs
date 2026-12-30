using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.returnenum;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public class ReturnsRepo : IReturnRepository
    {
        private readonly ApplicationDbContext _db;
        public ReturnsRepo(ApplicationDbContext db) => _db = db;

        // ---------- Returns ----------
        public Task<Order?> GetOrderForReturnAsync(Guid orderId, CancellationToken ct = default)
            => _db.Orders.Include(o => o.Items).Include(o => o.Pharmacy).Include(o => o.Warehouse)
                .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        public async Task<IReadOnlyDictionary<Guid, int>> GetReservedReturnQuantitiesAsync(Guid orderId, CancellationToken ct = default)
        {
            // Pending requests reserve quantity too, so two open requests
            // cannot together exceed what was received.
            var rows = await _db.ReturnRequestItems.AsNoTracking()
                .Where(i => i.ReturnRequest.OrderId == orderId &&
                            (i.ReturnRequest.Status == ReturnStatus.Pending ||
                             i.ReturnRequest.Status == ReturnStatus.Approved))
                .GroupBy(i => i.OrderItemId)
                .Select(g => new { OrderItemId = g.Key, Quantity = g.Sum(i => i.Quantity) })
                .ToListAsync(ct);
            return rows.ToDictionary(r => r.OrderItemId, r => r.Quantity);
        }

        public Task<ReturnRequest?> GetByIdAsync(Guid id, CancellationToken ct = default)
            => _db.ReturnRequests.Include(r => r.Order).Include(r => r.Pharmacy).Include(r => r.Warehouse)
                .Include(r => r.Items).ThenInclude(i => i.OrderItem)
                .FirstOrDefaultAsync(r => r.Id == id, ct);

        public async Task AddAsync(ReturnRequest request, CancellationToken ct = default)
            => await _db.ReturnRequests.AddAsync(request, ct);

        public async Task AddNotificationAsync(Notification notification, CancellationToken ct = default)
            => await _db.Notifications.AddAsync(notification, ct);

        public async Task<PagedResponse<ReturnRequest>> ListAsync(Guid? pharmacyId, Guid? branchId,
            Guid? warehouseId, ReturnListQuery query, CancellationToken ct = default)
        {
            var q = _db.ReturnRequests.AsNoTracking()
                .Include(r => r.Order).Include(r => r.Pharmacy).Include(r => r.Warehouse)
                .Include(r => r.Items).ThenInclude(i => i.OrderItem)
                .AsQueryable();
            if (pharmacyId is Guid pid) q = q.Where(r => r.PharmacyId == pid);
            if (branchId is Guid bid) q = q.Where(r => r.BranchId == bid);
            if (warehouseId is Guid wid) q = q.Where(r => r.WarehouseId == wid);
            if (query.Status is ReturnStatus status) q = q.Where(r => r.Status == status);
            if (query.WarehouseId is Guid w) q = q.Where(r => r.WarehouseId == w);
            if (query.PharmacyId is Guid p) q = q.Where(r => r.PharmacyId == p);
            if (query.OrderId is Guid o) q = q.Where(r => r.OrderId == o);
            if (query.DateFrom is DateTime from) q = q.Where(r => r.CreatedAt >= from);
            if (query.DateTo is DateTime to) q = q.Where(r => r.CreatedAt < to.AddDays(1));

            var total = await q.CountAsync(ct);
            var items = await q.OrderByDescending(r => r.CreatedAt)
                .Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
            return Page(items, query.PageNumber, query.PageSize, total);
        }

        public async Task<decimal> GetApprovedReturnAmountAsync(Guid orderId, CancellationToken ct = default)
            => await _db.ReturnRequests.AsNoTracking()
                .Where(r => r.OrderId == orderId && r.Status == ReturnStatus.Approved)
                .SumAsync(r => (decimal?)r.TotalAmount, ct) ?? 0m;
    
 private static PagedResponse<T> Page<T>(List<T> items, int pageNumber, int pageSize, int total)
        => new() { Items = items, PageNumber = pageNumber, PageSize = pageSize, TotalCount = total };
    }
}
