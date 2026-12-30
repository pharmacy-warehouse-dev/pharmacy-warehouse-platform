using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.warehouspricing;
using Pharmacy_Warehouse_Application.Interfaces.warehouse;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{
    // Warehouse payment-term pricing: cash tier and credit
    // 15/30/45/60 discounts for the signed-in warehouse.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Warehouse))]
    [Route("api/warehouse/pricing-tiers")]
    [Tags("Warehouse Admin - Pricing Tiers")]
    public sealed class WarehousePricingController : ControllerBase
    {
        private readonly IWarehousePricingService _pricingService;

        public WarehousePricingController(IWarehousePricingService pricingService)
            => _pricingService = pricingService;

        [HttpGet]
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
