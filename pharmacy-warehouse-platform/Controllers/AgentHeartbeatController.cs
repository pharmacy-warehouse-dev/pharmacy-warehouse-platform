using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Agent;

namespace pharmacy_warehouse_platform.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/agent")]
    [Tags("Warehouse Agent - Heartbeat")]
    public sealed class AgentHeartbeatController
       : ControllerBase
    {
        private readonly IAgentHeartbeatService
            _heartbeatService;

        public AgentHeartbeatController(
            IAgentHeartbeatService heartbeatService)
        {
            _heartbeatService =
                heartbeatService;
        }

        [HttpPost("heartbeat")]
        [ProducesResponseType(
            typeof(ApiResponse<AgentConnectionStatusDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status400BadRequest)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status403Forbidden)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status404NotFound)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Heartbeat(
            [FromBody] HeartbeatRequestDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState(
                        "Validation failed.",
                        ModelState));
            }

            var result =
                await _heartbeatService.ReceiveAsync(
                    User,
                    request,
                    cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode,
                        result.Message,
                        result.Errors));
            }

            return Ok(
                ApiResponse<AgentConnectionStatusDto>.Success(
                    StatusCodes.Status200OK,
                    result.Message,
                    result.Data!));
        }
    }
}