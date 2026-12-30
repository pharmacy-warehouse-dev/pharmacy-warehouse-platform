using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.returnenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly ApplicationDbContext _db;
        public ReportRepository(ApplicationDbContext db) => _db = db;
        public async Task<IReadOnlyList<OrderReportRow>> GetOrdersAsync(Guid? pharmacyId, Guid? branchId,
         Guid? warehouseId, ReportQuery query, CancellationToken ct = default)
        {
            var q = _db.Orders.AsNoTracking().AsQueryable();
            if (pharmacyId is Guid pid) q = q.Where(o => o.PharmacyId == pid);
            if (branchId is Guid bid) q = q.Where(o => o.BranchId == bid);
            if (warehouseId is Guid wid) q = q.Where(o => o.WarehouseId == wid);
            if (query.WarehouseId is Guid w) q = q.Where(o => o.WarehouseId == w);
            if (query.OrderStatus is OrderStatus s) q = q.Where(o => o.Status == s);
            if (query.DateFrom is DateTime from) q = q.Where(o => o.PlacedAt >= from);
            if (query.DateTo is DateTime to) q = q.Where(o => o.PlacedAt < to.AddDays(1));

            var rows = await q.OrderBy(o => o.PlacedAt).Select(o => new
            {
                o.Id,
                o.Sequence,
                o.PlacedAt,
                o.PharmacyId,
                PharmacyName = o.Pharmacy.Name,
                o.BranchId,
                o.WarehouseId,
                WarehouseName = o.Warehouse.Name,
                o.Status,
                o.Subtotal,
                o.DiscountTotal,
                o.Total,
                o.CompletedAt
            }).ToListAsync(ct);

            return rows.Select(r => new OrderReportRow(r.Id,
                $"ORD-{r.PlacedAt.Year}-{r.Sequence:D6}", r.PharmacyId, r.PharmacyName,
                r.BranchId, r.WarehouseId, r.WarehouseName, r.Status,
                r.Subtotal, r.DiscountTotal, r.Total, r.PlacedAt, r.CompletedAt)).ToList();
        }

        public async Task<IReadOnlyDictionary<Guid, decimal>> GetApprovedReturnsByOrderAsync(
            IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default)
        {
            if (orderIds.Count == 0) return new Dictionary<Guid, decimal>();
            var rows = await _db.ReturnRequests.AsNoTracking()
                .Where(r => orderIds.Contains(r.OrderId) && r.Status == ReturnStatus.Approved)
                .GroupBy(r => r.OrderId)
                .Select(g => new { OrderId = g.Key, Amount = g.Sum(r => r.TotalAmount) })
                .ToListAsync(ct);
            return rows.ToDictionary(r => r.OrderId, r => r.Amount);
        }

        public async Task<IReadOnlyList<ItemMovementRow>> GetItemMovementAsync(Guid? pharmacyId, Guid? branchId,
            Guid? warehouseId, ReportQuery query, CancellationToken ct = default)
        {
            var sold = _db.OrderItems.AsNoTracking()
                .Where(i => i.Order.Status == OrderStatus.Completed);
            if (pharmacyId is Guid pid) sold = sold.Where(i => i.Order.PharmacyId == pid);
            if (branchId is Guid bid) sold = sold.Where(i => i.Order.BranchId == bid);
            if (warehouseId is Guid wid) sold = sold.Where(i => i.Order.WarehouseId == wid);
            if (query.DateFrom is DateTime from) sold = sold.Where(i => i.Order.PlacedAt >= from);
            if (query.DateTo is DateTime to) sold = sold.Where(i => i.Order.PlacedAt < to.AddDays(1));

            var soldRows = await sold.GroupBy(i => new { i.BarcodeSnapshot, i.NameArSnapshot, i.NameEnSnapshot })
                .Select(g => new
                {
                    g.Key.BarcodeSnapshot,
                    g.Key.NameArSnapshot,
                    g.Key.NameEnSnapshot,
                    Quantity = g.Sum(i => i.Quantity),
                    Amount = g.Sum(i => i.LineTotal)
                }).ToListAsync(ct);

            var returned = _db.ReturnRequestItems.AsNoTracking()
                .Where(i => i.ReturnRequest.Status == ReturnStatus.Approved);
            if (pharmacyId is Guid rp) returned = returned.Where(i => i.ReturnRequest.PharmacyId == rp);
            if (branchId is Guid rb) returned = returned.Where(i => i.ReturnRequest.BranchId == rb);
            if (warehouseId is Guid rw) returned = returned.Where(i => i.ReturnRequest.WarehouseId == rw);

            var returnedRows = await returned.GroupBy(i => i.OrderItem.BarcodeSnapshot)
                .Select(g => new { Barcode = g.Key, Quantity = g.Sum(i => i.Quantity), Amount = g.Sum(i => i.LineTotal) })
                .ToListAsync(ct);
            var returnedByBarcode = returnedRows.ToDictionary(r => r.Barcode);

            return soldRows.Select(s =>
            {
                returnedByBarcode.TryGetValue(s.BarcodeSnapshot, out var r);
                return new ItemMovementRow(s.BarcodeSnapshot, s.NameArSnapshot, s.NameEnSnapshot,
                    s.Quantity, r?.Quantity ?? 0, s.Amount - (r?.Amount ?? 0m));
            }).OrderByDescending(r => r.SoldQuantity).ToList();
        }

        private static PagedResponse<T> Page<T>(List<T> items, int pageNumber, int pageSize, int total)
            => new() { Items = items, PageNumber = pageNumber, PageSize = pageSize, TotalCount = total };
    }
}