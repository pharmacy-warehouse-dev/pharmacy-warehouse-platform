using Pharmacy_Warehouse_Application.DTO.retunsdto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    public sealed record OrderReportRow(Guid Id, string OrderNumber, Guid PharmacyId, string PharmacyName,
    Guid? BranchId, Guid WarehouseId, string WarehouseName, pharmacy_warehouse_Domain.Enums.orderenums.OrderStatus Status,
    decimal Subtotal, decimal DiscountTotal, decimal Total, DateTime PlacedAt, DateTime? CompletedAt);

    public sealed record ItemMovementRow(string Barcode, string NameAr, string? NameEn,
        int SoldQuantity, int ReturnedQuantity, decimal NetAmount);

    public interface IReportRepository
    {
        Task<IReadOnlyList<OrderReportRow>> GetOrdersAsync(Guid? pharmacyId, Guid? branchId, Guid? warehouseId,
            ReportQuery query, CancellationToken ct = default);
        Task<IReadOnlyDictionary<Guid, decimal>> GetApprovedReturnsByOrderAsync(
            IReadOnlyCollection<Guid> orderIds, CancellationToken ct = default);
        Task<IReadOnlyList<ItemMovementRow>> GetItemMovementAsync(Guid? pharmacyId, Guid? branchId,
            Guid? warehouseId, ReportQuery query, CancellationToken ct = default);
    }
}
