using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public class Ratingrepository : IRatingRepository
    {
        private readonly ApplicationDbContext _db;
        public Ratingrepository(ApplicationDbContext db) => _db = db;
        public Task<Order?> GetOrderAsync(Guid orderId, CancellationToken ct = default)
        => _db.Orders.Include(o => o.Pharmacy).Include(o => o.Warehouse)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct);

        public Task<bool> ExistsForOrderAsync(Guid orderId, CancellationToken ct = default)
            => _db.WarehouseRatings.AnyAsync(r => r.OrderId == orderId, ct);

        public async Task AddAsync(WarehouseRating rating, CancellationToken ct = default)
            => await _db.WarehouseRatings.AddAsync(rating, ct);

        public async Task<(PagedResponse<WarehouseRating> Page, int Total, decimal AvgDelivery, decimal AvgAccuracy, decimal AvgPrice)>
            ListForWarehouseAsync(Guid warehouseId, RatingListQuery query, CancellationToken ct = default)
        {
            var q = _db.WarehouseRatings.AsNoTracking()
                .Include(r => r.Order).Include(r => r.Pharmacy)
                .Where(r => r.WarehouseId == warehouseId);
            if (query.DateFrom is DateTime from) q = q.Where(r => r.CreatedAt >= from);
            if (query.DateTo is DateTime to) q = q.Where(r => r.CreatedAt < to.AddDays(1));
            if (query.PharmacyId is Guid p) q = q.Where(r => r.PharmacyId == p);
            if (query.MinimumRating is decimal min)
                q = q.Where(r => (r.DeliverySpeed + r.QuantityAccuracy + r.Price) / 3m >= min);

            var total = await q.CountAsync(ct);
            var avgDelivery = total == 0 ? 0m : await q.AverageAsync(r => (decimal)r.DeliverySpeed, ct);
            var avgAccuracy = total == 0 ? 0m : await q.AverageAsync(r => (decimal)r.QuantityAccuracy, ct);
            var avgPrice = total == 0 ? 0m : await q.AverageAsync(r => (decimal)r.Price, ct);
            var items = await q.OrderByDescending(r => r.CreatedAt)
                .Skip((query.PageNumber - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
            return (Page(items, query.PageNumber, query.PageSize, total), total,
                Math.Round(avgDelivery, 2), Math.Round(avgAccuracy, 2), Math.Round(avgPrice, 2));
        }
        private static PagedResponse<T> Page<T>(List<T> items, int pageNumber, int pageSize, int total)
               => new() { Items = items, PageNumber = pageNumber, PageSize = pageSize, TotalCount = total };
    }
}
