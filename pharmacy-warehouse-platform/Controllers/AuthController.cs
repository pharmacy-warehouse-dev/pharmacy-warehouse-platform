using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Patient;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_platform.Authorization;

namespace pharmacy_warehouse_platform.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [Produces("application/json")]
    [Tags("Authentication - All Accounts")]
    public sealed class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [Authorize]
        [AllowPendingAccount]
        [HttpGet("me")]
        [ProducesResponseType(typeof(ApiResponse<CurrentUserResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Me()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdValue, out var userId))
            {
                return Unauthorized(ApiResponse.Failure(
                    StatusCodes.Status401Unauthorized,
                    "Authenticated user identifier is invalid."));
            }

            var result = await _authService.GetMe(userId);
            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            }

            return Ok(ApiResponse<CurrentUserResponseDto>.Success(
                result.StatusCode,
                result.Message,
                result.Data!));
        }

        [AllowAnonymous]
        [HttpPost("patient-register")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegisterPatient([FromBody] CreatePatientDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _authService.RegisterPatient(dto);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

            return StatusCode(result.StatusCode, ApiResponse.Success(result.StatusCode, result.Message));
        }

        [AllowAnonymous]
        [HttpPost("warehouse-register")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegisterWarehouse([FromForm] CreateWarehouseDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _authService.RegisterWarehouse(dto, cancellationToken);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

            return StatusCode(result.StatusCode, ApiResponse.Success(result.StatusCode, result.Message));
        }

        [AllowAnonymous]
        [HttpPost("pharmacy-register")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegisterPharmacy([FromBody] CreatePharmacyDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _authService.RegisterPharmacy(dto);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

            return StatusCode(result.StatusCode, ApiResponse.Success(result.StatusCode, result.Message));
        }

        [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
        [HttpPost("admin-register")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RegisterAdmin([FromBody] CreateAdminDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _authService.RegisterAdmin(dto);
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

            return StatusCode(result.StatusCode, ApiResponse.Success(result.StatusCode, result.Message));
        }

        [HttpPost("login")]
        [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _authService.Login(dto);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(
                result.StatusCode,
                ApiResponse<LoginResponseDto>.Success(result.StatusCode, result.Message, result.Data!));
        }

        [HttpPost("refresh")]
        [ProducesResponseType(typeof(ApiResponse<RefreshTokenResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _authService.Refresh(dto);

            if (!result.Succeeded)
            {
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(
                result.StatusCode,
                ApiResponse<RefreshTokenResponseDto>.Success(
                    result.StatusCode,
                    result.Message,
                    result.Data!));
        }

        [HttpPost("logout")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Logout([FromBody] LogoutDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _authService.Logout(dto);

            if (!result.Succeeded)
            {
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            }

            return NoContent();
        }
    }
}
