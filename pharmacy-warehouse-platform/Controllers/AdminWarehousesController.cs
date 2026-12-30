using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{


    [ApiController]
    [Route("api/admin/warehouses")]
    [Produces("application/json")]
    [Authorize(Roles = nameof(UserType.Admin))]
    [Tags("Platform Admin - Warehouse Accounts Management")]
    public sealed class AdminWarehousesController : ControllerBase
    {
        private readonly IAdminWarehouseService _warehouses;

        public AdminWarehousesController(IAdminWarehouseService warehouses)
        {
            _warehouses = warehouses;
        }

        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<PagedResponse<AdminWarehouseListItemDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetWarehouses([FromQuery] AdminWarehouseListQuery query, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            return ToActionResult(await _warehouses.GetAllAsync(query, cancellationToken));
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ApiResponse<AdminWarehouseDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetWarehouse(Guid id, CancellationToken cancellationToken) =>
            ToActionResult(await _warehouses.GetByIdAsync(id, cancellationToken));

        [HttpPost]
        // Bind the uploaded license image and nested warehouse fields from multipart/form-data.
        [Consumes("multipart/form-data")]
        [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
        [ProducesResponseType(typeof(ApiResponse<AdminWarehouseDetailsDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        // IFormFile cannot be bound from a JSON request body.
        public async Task<IActionResult> CreateWarehouse([FromForm] CreateWarehouseDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            return ToActionResult(await _warehouses.CreateAsync(dto, cancellationToken));
        }

        [HttpPost("{id:guid}/approve")]
        [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
        [ProducesResponseType(typeof(ApiResponse<AdminWarehouseDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ApproveWarehouse(Guid id, CancellationToken cancellationToken) =>
            ToActionResult(await _warehouses.ApproveAsync(id, cancellationToken));

        [HttpPost("{id:guid}/reject")]
        [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
        [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> RejectWarehouse(Guid id, [FromBody] ReasonRequestDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            return ToActionResult(await _warehouses.RejectAsync(id, dto, cancellationToken));
        }

        [HttpPost("{id:guid}/deactivate")]
        [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
        [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        // The service requires a reason DTO; bind and pass the request body instead of omitting it.
        public async Task<IActionResult> DeactivateWarehouse(Guid id, [FromBody] ReasonRequestDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            return ToActionResult(await _warehouses.DeactivateAsync(id, dto, cancellationToken));
        }

        [HttpPost("{id:guid}/reactivate")]
        [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
        [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ReactivateWarehouse(Guid id, CancellationToken cancellationToken) =>
            ToActionResult(await _warehouses.ReactivateAsync(id, cancellationToken));














        private IActionResult ToActionResult<T>(ServiceResult<T> result)
        {
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            if (result.StatusCode == StatusCodes.Status204NoContent)
                return NoContent();
            return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
        }
    }
}
