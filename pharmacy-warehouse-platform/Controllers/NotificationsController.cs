using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.notification;
using pharmacy_warehouse_platform.Authorization;

namespace pharmacy_warehouse_platform.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/notifications")]
    [Tags("Notifications - All Accounts")]
    public sealed class NotificationsController : ControllerBase
    {
        private readonly INotificationService _service;
        public NotificationsController(INotificationService service) => _service = service;
        [HttpPost("device-token")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegisterDeviceToken([FromBody] RegisterDeviceTokenDto request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            }
            var result = await _service.RegisterDeviceTokenAsync(
                request.Token,
                request.Platform,
                cancellationToken);
            return ToActionResult(result);
        }
        [HttpGet]
        [AllowPendingAccount]
        [ProducesResponseType(
      typeof(ApiResponse<
          PagedResponse<NotificationResponseDto>>),
      StatusCodes.Status200OK)]
        [ProducesResponseType(
      typeof(ApiResponse),
      StatusCodes.Status400BadRequest)]
        [ProducesResponseType(
      typeof(ApiResponse),
      StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetNotifications(
      [FromQuery] NotificationListQuery query,
      CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState(
                        "Validation failed.",
                        ModelState));
            }

            var result = await _service.GetNotificationsAsync(
                query,
                cancellationToken);

            return ToActionResult(result);
        }

        [HttpPost("{id:guid}/read")]
        [AllowPendingAccount]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]


        public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
            => ToActionResult(await _service.MarkAsReadAsync(id, cancellationToken));
        
        
        
        private IActionResult ToActionResult<T>(Pharmacy_Warehouse_Application.Common.ServiceResult<T> result)
        {
            if (!result.Succeeded)
            {
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
        }
    }
}
