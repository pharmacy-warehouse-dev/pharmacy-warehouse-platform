using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.agentcateloguedtos;
using Pharmacy_Warehouse_Application.Interfaces.Agent;

namespace pharmacy_warehouse_platform.Controllers
{
    // Local Agent catalogue sync. The controller only binds the
    // request, checks model validation and maps the service result
    // to the ApiResponse envelope; all rules live in the service.
    [ApiController]
    [Authorize]
    [Route("api/agent/catalogue")]
    [Tags("Warehouse Agent - Catalogue Sync")]
    public sealed class AgentCatalogueController : ControllerBase
    {
        private readonly IAgentCatalogueSyncService _catalogueSyncService;

        public AgentCatalogueController(
            IAgentCatalogueSyncService catalogueSyncService)
        {
            _catalogueSyncService = catalogueSyncService;
        }

        [HttpPost("sync")]
        [ProducesResponseType(
            typeof(ApiResponse<CatalogueSyncResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Sync(
            [FromBody] CatalogueSyncRequestDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _catalogueSyncService.SyncAsync(
                User, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<CatalogueSyncResponseDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpGet("sync-status")]
        [ProducesResponseType(
            typeof(ApiResponse<CatalogueSyncStatusDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SyncStatus(
            CancellationToken cancellationToken)
        {
            var result = await _catalogueSyncService.GetSyncStatusAsync(
                User, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<CatalogueSyncStatusDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }
    }
}
