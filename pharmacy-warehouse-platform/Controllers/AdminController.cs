using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Admin;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers;

[ApiController]
[Route("api/admin")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserType.Admin))]
public sealed class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<AdminSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await _adminService.GetSummaryAsync(cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("pharmacies")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<AdminPharmacyListItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPharmacies([FromQuery] AccountListQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.GetPharmaciesAsync(query, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("pharmacies/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPharmacyDetails(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.GetPharmacyDetailsAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors.Count == 0 ? null : result.Errors));

        return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
    }
}
