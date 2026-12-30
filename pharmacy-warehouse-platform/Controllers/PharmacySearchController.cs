using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.pharmacy_searchdtos;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{  // Pharmacy search over warehouse items. The controller only
    // binds/validates and maps to ApiResponse.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Pharmacy))]
    [Route("api/pharmacy")]
    [Tags("Pharmacy - Drug Search and Offers")]
    public sealed class PharmacySearchController : ControllerBase
    {
        private readonly IPharmacySearchService _searchService;

        public PharmacySearchController(IPharmacySearchService searchService)
            => _searchService = searchService;

        [HttpGet("search")]
        [ProducesResponseType(
            typeof(ApiResponse<PagedResponse<PharmacyOfferDto>>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Search(
            [FromQuery] PharmacySearchQuery query,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _searchService.SearchAsync(
                query, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<PagedResponse<PharmacyOfferDto>>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        // {id} is a warehouse item id; offers are the same item
        // (matched by barcode) in every covering warehouse.
        [HttpGet("drugs/{id:guid}/offers")]
        [ProducesResponseType(
            typeof(ApiResponse<IReadOnlyList<PharmacyOfferDto>>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetOffers(
            Guid id,
            [FromQuery] PaymentTerm paymentTerm = PaymentTerm.Cash,
            CancellationToken cancellationToken = default)
        {
            var result = await _searchService.GetOffersAsync(
                id, paymentTerm, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<IReadOnlyList<PharmacyOfferDto>>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }
    }
}
