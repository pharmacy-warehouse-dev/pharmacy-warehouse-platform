using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.DTO.warehouspricing;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
using Pharmacy_Warehouse_Application.Interfaces.warehouse;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{
    // Warehouse portal inventory. The controller only binds requests,
    // checks model validation and maps results to ApiResponse; the
    // warehouse identity and all rules live in the service.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Warehouse))]
    [Route("api/warehouse/items")]
    public sealed class WarehouseItemsController : ControllerBase
    {
        private readonly IWarehousePortalService _portalService;
        private readonly IWarehousePricingService _pricingService;

        public WarehouseItemsController(IWarehousePricingService warehousePricingService, IWarehousePortalService portalService)
        {
            _portalService = portalService;
            _pricingService = warehousePricingService;
        }

        [HttpGet]
        [ProducesResponseType(
            typeof(ApiResponse<PagedResponse<WarehouseItemResponseDto>>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetItems(
            [FromQuery] WarehouseItemListQuery query,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _portalService.GetItemsAsync(
                User, query, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<PagedResponse<WarehouseItemResponseDto>>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(
            typeof(ApiResponse<WarehouseItemResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateItem(
            Guid id,
            [FromBody] UpdateWarehouseItemDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _portalService.UpdateItemAsync(
                User, id, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<WarehouseItemResponseDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpGet("pricing")]
        [ProducesResponseType(
            typeof(ApiResponse<WarehousePricingDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPricing(
            CancellationToken cancellationToken)
        {
            var result = await _pricingService.GetPricingAsync(
                User, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<WarehousePricingDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpPut]
        [ProducesResponseType(
            typeof(ApiResponse<WarehousePricingDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse<WarehousePricingDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> UpdatePricing(
            [FromBody] UpdateWarehousePricingDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _pricingService.UpdatePricingAsync(
                User, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(
                result.StatusCode,
                ApiResponse<WarehousePricingDto>.Success(
                    result.StatusCode, result.Message, result.Data!));
        }
    }
}

