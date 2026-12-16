using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.Interfaces;

namespace pharmacy_warehouse_platform.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public sealed class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [ProducesResponseType(typeof(ApiResponse<ResponseUserDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Register([FromBody] UserRequestDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            }
            var result = await _authService.Register(dto);

            if (!result.Succeeded)
            {
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(result.StatusCode,ApiResponse<ResponseUserDto>.Success(result.StatusCode, result.Message, result.Data!));
        }

        [HttpPost("login")]
        [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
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
                ApiResponse<LoginResponseDto>.Success(result.StatusCode,result.Message,result.Data!));
        }

        [HttpPost("refresh")]
        [ProducesResponseType(typeof(ApiResponse<RefreshTokenResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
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
