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
    private readonly IAdminPharmacyBranchService _pharmacyBranchService;

    public AdminController(IAdminService adminService, IAdminPharmacyBranchService pharmacyBranchService)
    {
        _adminService = adminService;
        _pharmacyBranchService = pharmacyBranchService;
    }

    [Tags("Platform Admin - Dashboard and Audit Logs")]
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<AdminSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        var result = await _adminService.GetSummaryAsync(cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Dashboard and Audit Logs")]
    [HttpGet("audit-logs")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<AuditLogItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAuditLogs([FromQuery] AuditLogQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.GetAuditLogsAsync(query, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpGet("admins")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<AdminAccountDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAdmins([FromQuery] AdminAccountListQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.GetAdminsAsync(query, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpGet("admins/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminAccountDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdminDetails(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.GetAdminDetailsAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpPost("admins")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminAccountDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAdmin([FromBody] CreateAdminDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.CreateAdminAsync(request, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpPost("admins/{id:guid}/approve")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [ProducesResponseType(typeof(ApiResponse<AdminAccountDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApproveAdmin(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.ApproveAdminAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpPost("admins/{id:guid}/reject")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminAccountDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectAdmin(Guid id, [FromBody] ReasonRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.RejectAdminAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpPut("admins/{id:guid}/role")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminAccountDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeAdminRole(Guid id, [FromBody] ChangeAdminRoleDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.ChangeAdminRoleAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpPost("admins/{id:guid}/deactivate")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminAccountStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeactivateAdmin(Guid id, [FromBody] ReasonRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.DeactivateAdminAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Admin Accounts Management")]
    [HttpPost("admins/{id:guid}/reactivate")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [ProducesResponseType(typeof(ApiResponse<AdminAccountStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReactivateAdmin(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.ReactivateAdminAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Accounts Management")]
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

    [Tags("Platform Admin - Pharmacy Accounts Management")]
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

    [Tags("Platform Admin - Pharmacy Accounts Management")]
    [HttpPost("pharmacies/{id:guid}/approve")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApprovePharmacy(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.ApprovePharmacyAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Accounts Management")]
    [HttpPost("pharmacies/{id:guid}/reject")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectPharmacy(Guid id, [FromBody] ReasonRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.RejectPharmacyAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Accounts Management")]
    [HttpPost("pharmacies/{id:guid}/deactivate")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeactivatePharmacy(Guid id, [FromBody] ReasonRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.DeactivatePharmacyAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Accounts Management")]
    [HttpPost("pharmacies/{id:guid}/reactivate")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyStatusDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReactivatePharmacy(Guid id, CancellationToken cancellationToken)
    {
        var result = await _adminService.ReactivatePharmacyAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Accounts Management")]
    [HttpPut("pharmacies/{id:guid}/credit-eligibility")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetPharmacyCreditEligibility(Guid id, [FromBody] UpdateCreditEligibilityDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _adminService.SetPharmacyCreditEligibilityAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Branch Approvals")]
    [HttpGet("pharmacy-branches")]
    [ProducesResponseType(typeof(ApiResponse<PagedResponse<AdminPharmacyBranchListItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPharmacyBranches([FromQuery] AccountListQuery query, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _pharmacyBranchService.GetBranchesAsync(query, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Branch Approvals")]
    [HttpGet("pharmacy-branches/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyBranchDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPharmacyBranchDetails(Guid id, CancellationToken cancellationToken)
    {
        var result = await _pharmacyBranchService.GetBranchDetailsAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Branch Approvals")]
    [HttpPost("pharmacy-branches/{id:guid}/approve")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyBranchDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApprovePharmacyBranch(Guid id, CancellationToken cancellationToken)
    {
        var result = await _pharmacyBranchService.ApproveBranchAsync(id, cancellationToken);
        return ToActionResult(result);
    }

    [Tags("Platform Admin - Pharmacy Branch Approvals")]
    [HttpPost("pharmacy-branches/{id:guid}/reject")]
    [Authorize(Roles = nameof(AdminRole.SuperAdmin))]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<AdminPharmacyBranchDetailsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectPharmacyBranch(Guid id, [FromBody] ReasonRequestDto request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        var result = await _pharmacyBranchService.RejectBranchAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors.Count == 0 ? null : result.Errors));

        return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
    }
}
