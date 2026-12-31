using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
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
    private readonly IPharmacyBranchService _branchService;
    private readonly IPharmacyBranchEmployeeService _employeeService;
    private readonly IPharmacyWarehouseService _warehouseService;

    public PharmaciesController(IPharmacyPrescriptionRequestService prescriptionRequestService, IPharmacyBranchService branchService,
        IPharmacyBranchEmployeeService employeeService, IPharmacyWarehouseService warehouseService)
    {
        _prescriptionRequestService = prescriptionRequestService;
        _branchService = branchService;
        _employeeService = employeeService;
        _warehouseService = warehouseService;
    }

    [Tags("Pharmacy - Patient Requests and Covering Warehouses")]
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

    [Tags("Pharmacy - Patient Requests and Covering Warehouses")]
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

    [Tags("Pharmacy - Patient Requests and Covering Warehouses")]
    [HttpPost("requests/{id:guid}/offers")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<OfferDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOffer(Guid id, [FromBody] CreateOfferDto offer, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _prescriptionRequestService.CreateOfferAsync(id, offer, cancellationToken));
    }

    [Tags("Pharmacy - Patient Requests and Covering Warehouses")]
    [HttpPut("offers/{id:guid}")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<OfferDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateOffer(Guid id, [FromBody] CreateOfferDto offer, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _prescriptionRequestService.UpdateOfferAsync(id, offer, cancellationToken));
    }

    [Tags("Pharmacy - Patient Requests and Covering Warehouses")]
    [HttpGet("warehouses")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PharmacyWarehouseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCoveringWarehouses(CancellationToken cancellationToken)
    {
        return ToActionResult(await _warehouseService.GetCoveringWarehousesAsync(cancellationToken));
    }

    [Tags("Pharmacy Admin - Branches and Employees")]
    [HttpPost("branches")]
    [Authorize(Roles = nameof(MemberRole.PharmacyAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyBranchDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBranch([FromBody] PharmacyProfileDto branch, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _branchService.CreateBranchAsync(branch, cancellationToken));
    }

    [Tags("Pharmacy Admin - Branches and Employees")]
    [HttpGet("branches")]
    [Authorize(Roles = nameof(MemberRole.PharmacyAdmin))]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PharmacyBranchDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetBranches(CancellationToken cancellationToken)
    {
        return ToActionResult(await _branchService.GetBranchesAsync(cancellationToken));
    }

    [Tags("Pharmacy Admin - Branches and Employees")]
    [HttpPut("branches/{id:guid}")]
    [Authorize(Roles = nameof(MemberRole.PharmacyAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyBranchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateBranch(Guid id, [FromBody] PharmacyProfileDto branch, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _branchService.UpdateBranchAsync(id, branch, cancellationToken));
    }

    [Tags("Pharmacy Admin - Branches and Employees")]
    [HttpPost("branches/{id:guid}/deactivate")]
    [Authorize(Roles = nameof(MemberRole.PharmacyAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyBranchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeactivateBranch(Guid id, [FromBody] ReasonRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _branchService.DeactivateBranchAsync(id, request, cancellationToken));
    }

    [Tags("Pharmacy Admin - Branches and Employees")]
    [HttpPost("branches/{id:guid}/employees")]
    [Authorize(Roles = nameof(MemberRole.PharmacyAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyEmployeeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateBranchEmployee(Guid id, [FromBody] UserRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _employeeService.CreateEmployeeAsync(id, request, cancellationToken));
    }

    [Tags("Pharmacy Admin - Branches and Employees")]
    [HttpGet("branches/{id:guid}/employees")]
    [Authorize(Roles = nameof(MemberRole.PharmacyAdmin))]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PharmacyEmployeeDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBranchEmployees(Guid id, CancellationToken cancellationToken)
    {
        return ToActionResult(await _employeeService.GetEmployeesAsync(id, cancellationToken));
    }

    [Tags("Pharmacy Admin - Branches and Employees")]
    [HttpPost("employees/{id:guid}/deactivate")]
    [Authorize(Roles = nameof(MemberRole.PharmacyAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<PharmacyEmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeactivateBranchEmployee(Guid id, [FromBody] ReasonRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _employeeService.DeactivateEmployeeAsync(id, request, cancellationToken));
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

        return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
    }
}
