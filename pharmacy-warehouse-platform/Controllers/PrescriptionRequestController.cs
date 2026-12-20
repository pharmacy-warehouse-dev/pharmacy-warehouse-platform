using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest;
using Pharmacy_Warehouse_Application.services.interfaces;
using Pharmacy_Warehouse_Application.Services.Interfaces;

namespace pharmacy_warehouse_platform.Controllers
{
    [Route("api/patient/requests")]
    [ApiController]

    [Authorize(Roles = "Patient")]

    public class PrescriptionRequestController
    : ControllerBase
    {
        private readonly IPrescriptionRequestService _service;

        public PrescriptionRequestController(
            IPrescriptionRequestService service)
        {
            _service = service;
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(
            typeof(ApiResponse<PrescriptionRequestCreatedDto>),
            StatusCodes.Status201Created)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status400BadRequest)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status403Forbidden)]
        [ProducesResponseType(
            typeof(ApiResponse),
            StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Create(
            [FromForm] CreatePrescriptionRequestDto request,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState(
                        "Validation failed.",
                        ModelState));
            }

            var result =
                await _service.CreateAsync(
                    request,
                    cancellationToken);

            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(
                        result.StatusCode,
                        result.Message,
                        result.Errors));
            }

            return StatusCode(
                result.StatusCode,
                ApiResponse<PrescriptionRequestCreatedDto>.Success(
                    result.StatusCode,
                    result.Message,
                    result.Data!));
        }


        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestPageDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetMine(
            [FromQuery] PrescriptionRequestListQuery query,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));
            }

            var result = await _service.GetMineAsync(query, cancellationToken);
            return ToActionResult(result);
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetDetails(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await _service.GetDetailsAsync(id, cancellationToken);
            return ToActionResult(result);
        }

        [HttpPost("{id:guid}/cancel")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestCreatedDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Cancel(
            Guid id,
            CancellationToken cancellationToken)
        {
            var result = await _service.CancelAsync(id, cancellationToken);
            return ToActionResult(result);
        }

        [HttpGet("history")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestPageDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetHistory(
            [FromQuery] PrescriptionRequestListQuery query,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    ApiResponse.FromModelState(
                        "Validation failed.",
                        ModelState));
            }

            var result = await _service.GetHistoryAsync(
                query,
                cancellationToken);

            return ToActionResult(result);
        }

        private IActionResult ToActionResult<T>(Pharmacy_Warehouse_Application.Common.ServiceResult<T> result)
        {
            if (!result.Succeeded)
            {
                return StatusCode(
                    result.StatusCode,
                    ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));
            }

            return StatusCode(
                result.StatusCode,
                ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
        }
    }
}