using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{

    // Warehouse returns, ratings and sales report. Warehouse identity
    // always comes from the token inside the services.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Warehouse))]
    [Route("api/warehouse")]
    [Tags("Warehouse Admin - Returns, Ratings, Commission and Reports")]
    public sealed class WarehouseAfterOrderController : ControllerBase
    {
        private readonly IReturnService _returns;
        private readonly IRatingService _ratings;
        private readonly IReportService _reports;
        private readonly ICommissionService _commission;

        public WarehouseAfterOrderController(IReturnService returns, IRatingService ratings, IReportService reports, ICommissionService commission)
        {
            _returns = returns;
            _ratings = ratings;
            _reports = reports;
            _commission = commission;
        }

        [HttpGet("returns")]
        public async Task<IActionResult> Returns([FromQuery] ReturnListQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _returns.ListForWarehouseAsync(query, ct);
            return result.Succeeded
                ? Ok(ApiResponse<PagedResponse<ReturnDto>>.Success(200, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpPost("returns/{id:guid}/approve")]
        public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
        {
            var result = await _returns.ApproveAsync(id, ct);
            return result.Succeeded
                ? Ok(ApiResponse<ReturnDto>.Success(200, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpPost("returns/{id:guid}/reject")]
        public async Task<IActionResult> Reject(Guid id, [FromBody] RejectReturnDto dto, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _returns.RejectAsync(id, dto, ct);
            return result.Succeeded
                ? Ok(ApiResponse<ReturnDto>.Success(200, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpGet("ratings")]
        public async Task<IActionResult> Ratings([FromQuery] RatingListQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _ratings.ListForWarehouseAsync(query, ct);
            return result.Succeeded
                ? Ok(ApiResponse<WarehouseRatingsDto>.Success(200, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpGet("reports/sales")]
        public async Task<IActionResult> SalesReport([FromQuery] ReportQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _reports.WarehouseSalesAsync(query, ct);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            if (string.IsNullOrWhiteSpace(query.Format))
                return Ok(ApiResponse<SalesReportDto>.Success(200, result.Message, result.Data!));
            var file = await _reports.ExportAsync(result.Data!, "Warehouse sales report", query.Format, ct);
            return file.Succeeded
                ? File(file.Data!.Content, file.Data.ContentType, file.Data.FileName)
                : StatusCode(file.StatusCode, ApiResponse.Failure(file.StatusCode, file.Message, file.Errors));
        }

        [HttpGet("commission")]
        public async Task<IActionResult> Commission([FromQuery] CommissionListQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _commission.ListForWarehouseAsync(query, ct);
            return result.Succeeded
                ? Ok(ApiResponse<PagedResponse<CommissionDto>>.Success(200, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }
    }
}
