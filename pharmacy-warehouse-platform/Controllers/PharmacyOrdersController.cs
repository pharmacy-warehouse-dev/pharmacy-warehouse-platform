using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Orders;
using Pharmacy_Warehouse_Application.Interfaces.orders;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Controllers;

[ApiController]
[Route("api/pharmacy/orders")]
[Produces("application/json")]
[Authorize(Roles = nameof(UserType.Pharmacy))]
[Authorize(Roles = nameof(MemberRole.PharmacyAdmin) + "," + nameof(MemberRole.BranchEmployee))]
public sealed class PharmacyOrdersController : ControllerBase
{
    private readonly IPharmacyOrderService _orderService;

    public PharmacyOrdersController(IPharmacyOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(ApiResponse<CreateOrdersResultDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<CreateOrdersResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrders([FromBody] CreateOrdersRequestDto request, [FromQuery] Guid? branchId, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse.FromModelState("Validation failed.", ModelState));

        return ToActionResult(await _orderService.CreateOrdersAsync(request, branchId, cancellationToken));
    }

    private IActionResult ToActionResult<T>(ServiceResult<T> result)
    {
        if (!result.Succeeded)
            return StatusCode(result.StatusCode, ApiResponse.Failure(result.StatusCode, result.Message, result.Errors));

        return StatusCode(result.StatusCode, ApiResponse<T>.Success(result.StatusCode, result.Message, result.Data!));
    }
}
