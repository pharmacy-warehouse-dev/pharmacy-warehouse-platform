using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy.Shortage;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers;

[ApiController]
[Route("api/pharmacy/cart/import")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserType.Pharmacy))]
public sealed class PharmacyShortageImportController : ControllerBase
{
    private readonly IShortageImportService _importService;

    public PharmacyShortageImportController(IShortageImportService importService)
    {
        _importService = importService;
    }

    [HttpPost("excel")]
    [Tags("PharmacyCart")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<ShortageImportResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ImportExcel(IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file?.OpenReadStream();
        var result = await _importService.ImportExcelAsync(stream, file?.FileName, file?.Length ?? 0, cancellationToken);
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

        return StatusCode(result.StatusCode, ApiResponse<ShortageImportResultDto>.Success(result.StatusCode, result.Message, result.Data!));
    }

    [HttpPost("confirm")]
    [Tags("PharmacyCart")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<ConfirmShortageImportResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmImport([FromBody] ConfirmShortageImportRequestDto request, [FromQuery] Guid? branchId, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _importService.ConfirmImportAsync(request, branchId, cancellationToken);
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

        return StatusCode(result.StatusCode, ApiResponse<ConfirmShortageImportResultDto>.Success(result.StatusCode, result.Message, result.Data!));
    }
}


