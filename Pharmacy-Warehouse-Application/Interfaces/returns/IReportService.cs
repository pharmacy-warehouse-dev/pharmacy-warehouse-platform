using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.returns
{
    public interface IReportService
    {
        Task<ServiceResult<SalesReportDto>> AdminSalesAsync(ReportQuery query, CancellationToken ct = default);
        Task<ServiceResult<SalesReportDto>> WarehouseSalesAsync(ReportQuery query, CancellationToken ct = default);
        Task<ServiceResult<SalesReportDto>> PharmacyOrdersAsync(ReportQuery query, CancellationToken ct = default);
        Task<ServiceResult<ReportFileDto>> ExportAsync(SalesReportDto report, string title, string format, CancellationToken ct = default);
    }
}
