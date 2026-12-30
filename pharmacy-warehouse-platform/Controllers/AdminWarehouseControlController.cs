using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{
    // Admin control over one warehouse: settings and service area.
    // The controller only binds requests, checks model validation and
    // maps results to ApiResponse.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Admin))]
    [Route("api/admin/warehouses/{warehouseId:guid}")]
    [Tags("Platform Admin - Warehouse Settings and Service Area")]
    public sealed class AdminWarehouseControlController : ControllerBase
    {
        private readonly IAdminWarehouseControlService _controlService;

        public AdminWarehouseControlController(
            IAdminWarehouseControlService controlService)
        {
            _controlService = controlService;
        }

        [HttpPut("settings")]
        [ProducesResponseType(
            typeof(ApiResponse<WarehouseSettingsResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateSettings(
            Guid warehouseId,
            [FromBody] UpdateWarehouseSettingsDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _controlService.UpdateSettingsAsync(
                User, warehouseId, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<WarehouseSettingsResponseDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpGet("service-area")]
        [ProducesResponseType(
            typeof(ApiResponse<WarehouseServiceAreaDetailsDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetServiceArea(
            Guid warehouseId,
            CancellationToken cancellationToken)
        {
            var result = await _controlService.GetServiceAreaAsync(
                User, warehouseId, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<WarehouseServiceAreaDetailsDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpPost("service-area")]
        [ProducesResponseType(
            typeof(ApiResponse<WarehouseServiceAreaDetailsDto>),
            StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CreateServiceArea(
            Guid warehouseId,
            [FromBody] UpsertWarehouseServiceAreaDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _controlService.CreateServiceAreaAsync(
                User, warehouseId, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<WarehouseServiceAreaDetailsDto>.Success(
                    StatusCodes.Status201Created, result.Message, result.Data!));
        }

        [HttpPut("service-area")]
        [ProducesResponseType(
            typeof(ApiResponse<WarehouseServiceAreaDetailsDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateServiceArea(
            Guid warehouseId,
            [FromBody] UpsertWarehouseServiceAreaDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _controlService.UpdateServiceAreaAsync(
                User, warehouseId, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<WarehouseServiceAreaDetailsDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }
    }
}
