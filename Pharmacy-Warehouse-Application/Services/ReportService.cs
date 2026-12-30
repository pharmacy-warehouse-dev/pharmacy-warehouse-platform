using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{

    // Sales/purchase reports. Money metrics count completed orders only;
    // rejected/canceled/pending orders appear in counts, never in sales.
    // Net = Gross - Discounts - ApprovedReturns.
    public sealed class ReportService : IReportService
    {
        private readonly IPharmacyAccessService _pharmacyAccess;
        private readonly ICurrentUserService _currentUser;
        private readonly ICancellableRepository<Warehouse> _warehouses;
        private readonly IReportRepository _reports;

        public ReportService(IPharmacyAccessService pharmacyAccess, ICurrentUserService currentUser,
            ICancellableRepository<Warehouse> warehouses, IReportRepository reports)
        {
            _pharmacyAccess = pharmacyAccess;
            _currentUser = currentUser;
            _warehouses = warehouses;
            _reports = reports;
        }

        public Task<ServiceResult<SalesReportDto>> AdminSalesAsync(ReportQuery query, CancellationToken ct = default)
            => BuildAsync(null, null, null, query, ct);

        public async Task<ServiceResult<SalesReportDto>> WarehouseSalesAsync(ReportQuery query, CancellationToken ct = default)
        {
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId || userId == Guid.Empty)
                return ServiceResult<SalesReportDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);
            var warehouse = await _warehouses.GetByIdAsync(userId, ct);
            if (warehouse is null)
                return ServiceResult<SalesReportDto>.Failure("Warehouse account was not found.", StatusCodes.Status403Forbidden);
            if (!warehouse.IsActive || warehouse.ApprovalStatus != pharmacy_warehouse_Domain.Enums.UserEnums.ApprovalState.Approved)
                return ServiceResult<SalesReportDto>.Failure("Your warehouse must be active and approved to access this resource.", StatusCodes.Status403Forbidden);
            // Warehouse id always comes from the token, never the query.
            return await BuildAsync(null, null, warehouse.Id, query, ct);
        }

        public async Task<ServiceResult<SalesReportDto>> PharmacyOrdersAsync(ReportQuery query, CancellationToken ct = default)
        {
            var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: false, ct);
            if (!accessResult.Succeeded)
                return ServiceResult<SalesReportDto>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);
            var access = accessResult.Data!;
            var branchId = access.IsBranchEmployee ? access.Branch!.Id : (Guid?)null;
            return await BuildAsync(access.Pharmacy.Id, branchId, null, query, ct);
        }

        private async Task<ServiceResult<SalesReportDto>> BuildAsync(Guid? pharmacyId, Guid? branchId,
            Guid? warehouseId, ReportQuery query, CancellationToken ct)
        {
            if (query.DateFrom is DateTime from && query.DateTo is DateTime to && from > to)
                return ServiceResult<SalesReportDto>.Failure("DateFrom must be before DateTo.", 400);

            var orders = await _reports.GetOrdersAsync(pharmacyId, branchId, warehouseId, query, ct);
            var completed = orders.Where(o => o.Status == OrderStatus.Completed).ToList();
            var returnsByOrder = await _reports.GetApprovedReturnsByOrderAsync(
                completed.Select(o => o.Id).ToList(), ct);
            var movement = await _reports.GetItemMovementAsync(pharmacyId, branchId, warehouseId, query, ct);

            decimal Gross(IEnumerable<OrderReportRow> rows) => rows.Sum(o => o.Subtotal);
            decimal Discounts(IEnumerable<OrderReportRow> rows) => rows.Sum(o => o.DiscountTotal);
            decimal Returns(IEnumerable<OrderReportRow> rows) => rows.Sum(o => returnsByOrder.GetValueOrDefault(o.Id));

            var groups = GroupOrders(completed, query.GroupBy)
                .Select(g => new ReportGroupDto(g.Key, g.Rows.Count, g.Rows.Count,
                    Gross(g.Rows), Discounts(g.Rows), Returns(g.Rows),
                    Gross(g.Rows) - Discounts(g.Rows) - Returns(g.Rows)))
                .ToList();

            var report = new SalesReportDto
            {
                DateFrom = query.DateFrom,
                DateTo = query.DateTo,
                TotalOrders = orders.Count,
                CompletedOrders = completed.Count,
                RejectedOrders = orders.Count(o => o.Status == OrderStatus.Rejected),
                CanceledOrders = orders.Count(o => o.Status == OrderStatus.Canceled),
                PendingOrders = orders.Count(o => o.Status is OrderStatus.New or OrderStatus.Confirmed
                    or OrderStatus.Processing or OrderStatus.Shipped),
                GrossSales = Gross(completed),
                Discounts = Discounts(completed),
                ApprovedReturns = Returns(completed),
                NetSales = Gross(completed) - Discounts(completed) - Returns(completed),
                Groups = groups,
                ItemMovement = movement.Select(m => new ItemMovementDto(m.Barcode, m.NameAr, m.NameEn,
                    m.SoldQuantity, m.ReturnedQuantity, m.SoldQuantity - m.ReturnedQuantity,
                    m.NetAmount)).ToList()
            };

            return ServiceResult<SalesReportDto>.Success(report, "Report generated.");
        }

        private static IEnumerable<(string Key, List<OrderReportRow> Rows)> GroupOrders(
            List<OrderReportRow> completed, string? groupBy)
        {
            Func<OrderReportRow, string> key = (groupBy ?? "warehouse").Trim().ToLowerInvariant() switch
            {
                "day" => o => o.PlacedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "month" => o => o.PlacedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                "status" => o => o.Status.ToString(),
                _ => o => o.WarehouseName
            };
            return completed.GroupBy(key).OrderBy(g => g.Key)
                .Select(g => (g.Key, g.ToList()));
        }

        public Task<ServiceResult<ReportFileDto>> ExportAsync(SalesReportDto report, string title,
            string format, CancellationToken ct = default)
        {
            var rows = new List<string[]>
        {
            new[] { title },
            new[] { "Total orders", report.TotalOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "Completed orders", report.CompletedOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "Rejected orders", report.RejectedOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "Canceled orders", report.CanceledOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "Pending orders", report.PendingOrders.ToString(CultureInfo.InvariantCulture) },
            new[] { "Gross sales", Money(report.GrossSales) },
            new[] { "Discounts", Money(report.Discounts) },
            new[] { "Approved returns", Money(report.ApprovedReturns) },
            new[] { "Net sales", Money(report.NetSales) },
            Array.Empty<string>(),
            new[] { "Group", "Orders", "Gross", "Discounts", "Returns", "Net" }
        };
            rows.AddRange(report.Groups.Select(g => new[]
                { g.Key, g.TotalOrders.ToString(CultureInfo.InvariantCulture),
              Money(g.GrossSales), Money(g.Discounts), Money(g.ApprovedReturns), Money(g.NetSales) }));
            rows.Add(Array.Empty<string>());
            rows.Add(new[] { "Barcode", "Item", "Sold", "Returned", "Net quantity", "Net amount" });
            rows.AddRange(report.ItemMovement.Select(m => new[]
                { m.Barcode, m.NameAr, m.SoldQuantity.ToString(CultureInfo.InvariantCulture),
              m.ReturnedQuantity.ToString(CultureInfo.InvariantCulture),
              m.NetQuantity.ToString(CultureInfo.InvariantCulture), Money(m.NetAmount) }));

            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture);
            var file = format.Trim().ToLowerInvariant() switch
            {
                "excel" => new ReportFileDto(ToSpreadsheetXml(rows),
                    "application/vnd.ms-excel", $"report-{stamp}.xls"),
                "pdf" => new ReportFileDto(ToPdf(rows), "application/pdf", $"report-{stamp}.pdf"),
                _ => null
            };
            return Task.FromResult(file is null
                ? ServiceResult<ReportFileDto>.Failure("Format must be excel or pdf.", 400)
                : ServiceResult<ReportFileDto>.Success(file, "Report exported."));
        }

        private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

        // SpreadsheetML: opens directly in Excel without extra packages.
        private static byte[] ToSpreadsheetXml(List<string[]> rows)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.Append("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" ");
            sb.Append("xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
            sb.Append("<Worksheet ss:Name=\"Report\"><Table>");
            foreach (var row in rows)
            {
                sb.Append("<Row>");
                foreach (var cell in row)
                    sb.Append("<Cell><Data ss:Type=\"String\">")
                      .Append(System.Security.SecurityElement.Escape(cell))
                      .Append("</Data></Cell>");
                sb.Append("</Row>");
            }
            sb.Append("</Table></Worksheet></Workbook>");
            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        // Minimal one-font PDF with the same rows as text lines.
        private static byte[] ToPdf(List<string[]> rows)
        {
            var lines = rows.Select(r => string.Join("   ", r)).ToList();
            var content = new StringBuilder("BT /F1 10 Tf 40 800 Td 14 TL\n");
            foreach (var line in lines.Take(55))
            {
                var safe = line.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
                // Keep the PDF ASCII-safe; Arabic names stay in Excel/JSON.
                safe = new string(safe.Select(c => c < 128 ? c : '?').ToArray());
                content.Append('(').Append(safe).Append(") Tj T*\n");
            }
            content.Append("ET");
            var stream = content.ToString();
            var objects = new[]
            {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {Encoding.ASCII.GetByteCount(stream)} >>\nstream\n{stream}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        };
            var pdf = new StringBuilder("%PDF-1.4\n");
            var offsets = new List<int>();
            for (var i = 0; i < objects.Length; i++)
            {
                offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
                pdf.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n");
            }
            var xref = Encoding.ASCII.GetByteCount(pdf.ToString());
            pdf.Append("xref\n0 ").Append(objects.Length + 1).Append('\n');
            pdf.Append("0000000000 65535 f \n");
            foreach (var offset in offsets)
                pdf.Append(offset.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
            pdf.Append("trailer\n<< /Size ").Append(objects.Length + 1)
               .Append(" /Root 1 0 R >>\nstartxref\n").Append(xref).Append("\n%%EOF");
            return Encoding.ASCII.GetBytes(pdf.ToString());
        }
    }
}