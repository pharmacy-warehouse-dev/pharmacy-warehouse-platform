using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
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
    [Tags("Warehouse Admin - Items Management")]
    public sealed class WarehouseItemsController : ControllerBase
    {
        private readonly IWarehousePortalService _portalService;

        public WarehouseItemsController(IWarehousePortalService portalService)
        {
            _portalService = portalService;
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
    }
}

