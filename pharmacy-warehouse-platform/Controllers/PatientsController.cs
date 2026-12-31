using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Patient;
using Pharmacy_Warehouse_Application.DTO.Patient.prescription;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_platform.Authorization;

namespace pharmacy_warehouse_platform.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    [Authorize(Roles = nameof(UserType.Patient))]
    [Tags("Patient - Prescription Requests")]
    public sealed class PatientsController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IPrescriptionRequestService _prescriptionRequestService;

        public PatientsController(IAuthService authService, IPrescriptionRequestService prescriptionRequestService)
        {
            _authService = authService;
            _prescriptionRequestService = prescriptionRequestService;
        }

        [HttpPut("me")]
        [AllowPendingAccount]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateMe([FromBody] UpdatePatientProfileDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _authService.UpdatePatientProfile(dto);
            return ToActionResult(result);
        }

        [HttpPut("me/location")]
        [AllowPendingAccount]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateLocation([FromBody] GeoPointDto location)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _authService.UpdatePatientLocation(location);
            return ToActionResult(result);
        }

        [HttpPost("requests")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestCreatedDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CreatePrescriptionRequest([FromForm] CreatePrescriptionRequestDto request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _prescriptionRequestService.CreateAsync(request, cancellationToken);
            return ToActionResult(result);
        }

        [HttpPut("requests/{id:guid}")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestUpdatedDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdatePrescriptionRequest(Guid id, [FromForm] UpdatePrescriptionRequestDto request, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            return ToActionResult(await _prescriptionRequestService.UpdateAsync(id, request, cancellationToken));
        }

        [HttpGet("requests")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestPageDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetPrescriptionRequests([FromQuery] PrescriptionRequestListQuery query, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _prescriptionRequestService.GetMineAsync(query, cancellationToken);
            return ToActionResult(result);
        }

        [HttpGet("requests/{id:guid}")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPrescriptionRequestDetails(Guid id, CancellationToken cancellationToken)
        {
            var result = await _prescriptionRequestService.GetDetailsAsync(id, cancellationToken);
            return ToActionResult(result);
        }

        [HttpGet("requests/{id:guid}/offers")]
        [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<OfferDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPrescriptionRequestOffers(Guid id, CancellationToken cancellationToken)
        {
            var result = await _prescriptionRequestService.GetOffersAsync(id, cancellationToken);
            return ToActionResult(result);
        }

        [HttpPost("requests/{id:guid}/approve")]
        [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ApprovedOfferSummaryDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ApprovePrescriptionOffers(Guid id, [FromBody] ApproveOffersDto dto, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _prescriptionRequestService.ApproveOffersAsync(id, dto, cancellationToken);
            return ToActionResult(result);
        }

        [HttpPost("requests/{id:guid}/cancel")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestCreatedDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CancelPrescriptionRequest(Guid id, CancellationToken cancellationToken)
        {
            var result = await _prescriptionRequestService.CancelAsync(id, cancellationToken);
            return ToActionResult(result);
        }

        [HttpGet("requests/history")]
        [ProducesResponseType(typeof(ApiResponse<PrescriptionRequestPageDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetPrescriptionRequestHistory([FromQuery] PrescriptionRequestListQuery query, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

            var result = await _prescriptionRequestService.GetHistoryAsync(query, cancellationToken);
            return ToActionResult(result);
        }

        private IActionResult ToActionResult<T>(ServiceResult<T> result)
        {
            if (!result.Succeeded)
                return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

            return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
        }
    }
}
