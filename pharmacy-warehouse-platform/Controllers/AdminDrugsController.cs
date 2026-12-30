using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.DTO.drugs;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Admin;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers
{
    // Platform drugs (the drugs the platform itself sells), managed
    // by the admin. Unrelated to warehouse inventory. The controller
    // only binds requests, checks model validation and maps results
    // to the ApiResponse envelope.
    [ApiController]
    [Authorize(Roles = nameof(UserType.Admin))]
    [Route("api/admin/drugs")]
    [Tags("Platform Admin - Drug Catalogue Management")]
    public sealed class AdminDrugsController : ControllerBase
    {
        private readonly IAdminDrugService _drugService;

        public AdminDrugsController(IAdminDrugService drugService)
        {
            _drugService = drugService;
        }

        [HttpGet]
        [ProducesResponseType(
            typeof(ApiResponse<PagedResponse<DrugResponseDto>>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetDrugs(
            [FromQuery] DrugListQuery query,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _drugService.GetDrugsAsync(
                User, query, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<PagedResponse<DrugResponseDto>>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpPost]
        [ProducesResponseType(
            typeof(ApiResponse<DrugResponseDto>),
            StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CreateDrug(
            [FromBody] CreateDrugDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _drugService.CreateDrugAsync(
                User, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<DrugResponseDto>.Success(
                    StatusCodes.Status201Created, result.Message, result.Data!));
        }

        [HttpPut("{id:guid}")]
        [ProducesResponseType(
            typeof(ApiResponse<DrugResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateDrug(
            Guid id,
            [FromBody] UpdateDrugDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _drugService.UpdateDrugAsync(
                User, id, request, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<DrugResponseDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }

        [HttpPost("{id:guid}/deactivate")]
        [ProducesResponseType(
            typeof(ApiResponse<DrugResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeactivateDrug(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await _drugService.DeactivateDrugAsync(
                User, id, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<DrugResponseDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }
        [HttpPost("{id:guid}/reactivate")]
        [ProducesResponseType(
            typeof(ApiResponse<DrugResponseDto>),
            StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> reactivateDrug(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await _drugService.reactivateDrugAsync(
                User, id, cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode, result.Message, result.Errors));
            }

            return Ok(
                ApiResponse<DrugResponseDto>.Success(
                    StatusCodes.Status200OK, result.Message, result.Data!));
        }
    }
}
