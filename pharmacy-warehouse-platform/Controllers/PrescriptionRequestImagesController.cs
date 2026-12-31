using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers;

[ApiController]
[Route("api/prescription-requests")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserType.Patient) + "," + nameof(UserType.Pharmacy))]
[Tags("Patient - Prescription Images")]
public sealed class PrescriptionRequestImagesController : ControllerBase
{
    private readonly IPrescriptionRequestImageService _imageService;

    public PrescriptionRequestImagesController(IPrescriptionRequestImageService imageService)
    {
        _imageService = imageService;
    }

    [HttpGet("{id:guid}/image")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetRequestImage(Guid id, CancellationToken cancellationToken)
    {
        var result = await _imageService.GetAsync(id, cancellationToken);
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

        var file = result.Data!;
        return File(file.Content, file.ContentType, file.FileName, enableRangeProcessing: true);
    }
}
