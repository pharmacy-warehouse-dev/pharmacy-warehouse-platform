using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{

    // Admin commission records and platform sales report.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Admin))]
    [Route("api/admin")]
    [Tags("Platform Admin - Commission and Sales Reports")]
    public sealed class AdminAfterOrderController : ControllerBase
    {
        private readonly ICommissionService _commission;
        private readonly IReportService _reports;

        public AdminAfterOrderController(ICommissionService commission, IReportService reports)
        {
            _commission = commission;
            _reports = reports;
        }

        [HttpGet("commission")]
        public async Task<IActionResult> Commission([FromQuery] CommissionListQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _commission.ListAsync(query, ct);
            return result.Succeeded
                ? Ok(ApiResponse<PagedResponse<CommissionDto>>.Success(200, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpGet("reports/sales")]
        public async Task<IActionResult> SalesReport([FromQuery] ReportQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _reports.AdminSalesAsync(query, ct);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            if (string.IsNullOrWhiteSpace(query.Format))
                return Ok(ApiResponse<SalesReportDto>.Success(200, result.Message, result.Data!));
            var file = await _reports.ExportAsync(result.Data!, "Platform sales report", query.Format, ct);
            return file.Succeeded
                ? File(file.Data!.Content, file.Data.ContentType, file.Data.FileName)
                : StatusCode(file.StatusCode, ApiResponse.Failure(file.StatusCode, file.Message, file.Errors));
        }
    }
}