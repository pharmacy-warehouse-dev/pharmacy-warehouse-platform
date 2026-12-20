using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers;

[ApiController]
[Route("api/pharmacy")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserType.Pharmacy))]
public sealed class PharmaciesController : ControllerBase
{
    private readonly IPharmacyPrescriptionRequestService _prescriptionRequestService;

    public PharmaciesController(IPharmacyPrescriptionRequestService prescriptionRequestService)
    {
        _prescriptionRequestService = prescriptionRequestService;
    }

    [HttpGet("requests")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyRequestPageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetRequests([FromQuery] PharmacyRequestListQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _prescriptionRequestService.GetIncomingAsync(query, cancellationToken));
    }

    [HttpGet("requests/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyRequestDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetRequestDetails(Guid id, CancellationToken cancellationToken)
    {
        return ToActionResult(await _prescriptionRequestService.GetDetailsAsync(id, cancellationToken));
    }

    [HttpGet("requests/{id:guid}/image")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetRequestImage(Guid id, CancellationToken cancellationToken)
    {
        var result = await _prescriptionRequestService.GetPrescriptionImageAsync(id, cancellationToken);
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

        var file = result.Data!;
        return File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

        return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
    }
}
