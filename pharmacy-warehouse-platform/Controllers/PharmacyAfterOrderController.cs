using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{
    // Pharmacy returns, rating and purchase report. The controller only
    // binds/validates and maps to ApiResponse; rules live in services.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Pharmacy))]
    [Route("api/pharmacy")]
    [Tags("Pharmacy - Returns, Ratings and Reports")]
    public sealed class PharmacyAfterOrderController : ControllerBase
    {
        private readonly IReturnService _returns;
        private readonly IRatingService _ratings;
        private readonly IReportService _reports;

        public PharmacyAfterOrderController(IReturnService returns, IRatingService ratings, IReportService reports)
        {
            _returns = returns;
            _ratings = ratings;
            _reports = reports;
        }

        [HttpPost("orders/{id:guid}/returns")]
        public async Task<IActionResult> CreateReturn(Guid id, [FromBody] CreateReturnRequestDto dto, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _returns.CreateAsync(id, dto, ct);
            return result.Succeeded
                ? StatusCode(result.StatusCode, ApiResponse<ReturnDto>.Success(result.StatusCode, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpGet("returns")]
        public async Task<IActionResult> Returns([FromQuery] ReturnListQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _returns.ListForPharmacyAsync(query, ct);
            return result.Succeeded
                ? Ok(ApiResponse<PagedResponse<ReturnDto>>.Success(200, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpPost("orders/{id:guid}/rating")]
        public async Task<IActionResult> Rate(Guid id, [FromBody] CreateRatingDto dto, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _ratings.CreateAsync(id, dto, ct);
            return result.Succeeded
                ? StatusCode(result.StatusCode, ApiResponse<RatingDto>.Success(result.StatusCode, result.Message, result.Data!))
                : StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
        }

        [HttpGet("reports/orders")]
        public async Task<IActionResult> OrdersReport([FromQuery] ReportQuery query, CancellationToken ct)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            var result = await _reports.PharmacyOrdersAsync(query, ct);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            if (string.IsNullOrWhiteSpace(query.Format))
                return Ok(ApiResponse<SalesReportDto>.Success(200, result.Message, result.Data!));
            var file = await _reports.ExportAsync(result.Data!, "Pharmacy orders report", query.Format, ct);
            return file.Succeeded
                ? File(file.Data!.Content, file.Data.ContentType, file.Data.FileName)
                : StatusCode(file.StatusCode, ApiResponse.Failure(file.StatusCode, file.Message, file.Errors));
        }
    }
}