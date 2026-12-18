using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.Services.Implementation;
using Pharmacy_Warehouse_Application.Services.Interfaces;

namespace pharmacy_warehouse_platform.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]

    public class AgentHearthbeatController : ControllerBase
    {
        private readonly IAgentHeartbeatService _service;
        public AgentHearthbeatController(IAgentHeartbeatService service) => _service = service;

        [HttpPost("heartbeat")]
        public async Task<IActionResult> Heartbeat([FromBody] HeartbeatRequestDto request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState(
                        "Validation failed.",
                        ModelState
                    )
                );
            }
            var result = await _service.ReceiveAsync(User, request, cancellationToken);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            return Ok(ApiResponse<AgentConnectionStatusDto>.Success(200, result.Message, result.Data!));
        }
    }
}