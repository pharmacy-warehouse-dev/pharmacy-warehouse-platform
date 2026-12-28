using Microsoft.AspNetCore.Authorization;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using pharmacy_warehouse_Infrastructure.Persistence;
using pharmacy_warehouse_platform;
using pharmacy_warehouse_platform.Authorization;
using System.Security.Claims;

namespace pharmacy_warehouse_platform.Middleware;

public sealed class AccountApprovalMiddleware
{
     private readonly RequestDelegate _next;
  //  private readonly ICancellableUnitOfWork unitOfWork;

    public AccountApprovalMiddleware(RequestDelegate next)
    {
        _next = next;
       
    }

    public async Task InvokeAsync(
         HttpContext context,
    IIdentityUserService identityUsers,
    ICancellableUnitOfWork unitOfWork,
    ICancellableRepository<Pharmacy> pharmacyRepository,
    ICancellableRepository<PharmacyBranch> branchRepository
 )
    {
        var endpoint = context.GetEndpoint();

         if (endpoint is null ||
            endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null ||
            endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Count == 0 ||
            context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

         var userIdValue =
            context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!Guid.TryParse(userIdValue, out var userId))
        {
            await WriteFailureAsync(
                context,
                StatusCodes.Status401Unauthorized,
                "Authenticated account was not found.");

            return;
        }

         var user = await identityUsers.FindByIdAsync(userId);

        if (user is null)
        {
            await WriteFailureAsync(
                context,
                StatusCodes.Status401Unauthorized,
                "Authenticated account was not found.");

            return;
        }

     
        if (user is Admin admin &&
            !HasCurrentAdminRoleClaim(context.User, admin.Role))
        {
 
            await WriteFailureAsync(
                context,
                StatusCodes.Status401Unauthorized,
                "Admin role changed. Refresh your access token and try again.");

            return;
        }

        if (!HasCurrentMemberRoleClaims(context.User, user))
        {
            await WriteFailureAsync(
                context,
                StatusCodes.Status401Unauthorized,
                "Pharmacy role changed. Refresh your access token and try again.");

            return;
        }

        if (user is PharmacyEmployee employee &&
            endpoint.Metadata.GetMetadata<AllowPendingAccountAttribute>() is null)
        {
            var parentPharmacy = await pharmacyRepository.GetByIdAsync(employee.ParentPharmacyId, context.RequestAborted);
            var branch = await branchRepository.FirstOrDefaultAsync(
                candidate => candidate.Id == employee.BranchId && candidate.ParentPharmacyId == employee.ParentPharmacyId,
                context.RequestAborted);

            if (parentPharmacy is null || branch is null)
            {
                await WriteFailureAsync(
                    context,
                    StatusCodes.Status404NotFound,
                    "Pharmacy branch was not found.");

                return;
            }

            if (!parentPharmacy.CanOperate() || !branch.CanOperate())
            {
                await WriteFailureAsync(
                    context,
                    StatusCodes.Status403Forbidden,
                    !parentPharmacy.CanOperate()
                        ? "Your pharmacy must be active and approved to access this resource."
                        : "Your branch must be active and approved to access this resource.");

                return;
            }
        }

         if (user.ApprovalStatus == ApprovalState.Pending &&
            endpoint.Metadata.GetMetadata<AllowPendingAccountAttribute>() is not null)
         {
            await _next(context);
            return;
         }

        var failureMessage = GetAccessFailure(user);

        if (failureMessage is not null)
        {
            await WriteFailureAsync(
                context,
                StatusCodes.Status403Forbidden,
                failureMessage);

            return;
        }

        await _next(context);
    }

    private static bool HasCurrentAdminRoleClaim(
        ClaimsPrincipal principal,
        AdminRole currentRole)
    {
      
        var adminRoleClaims = principal
            .FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Where(value =>
                Enum.TryParse<AdminRole>(
                    value,
                    ignoreCase: true,
                    out _))
            .ToArray();
 
        return adminRoleClaims.Length == 1 &&
               Enum.TryParse<AdminRole>(
                   adminRoleClaims[0],
                   ignoreCase: true,
                   out var tokenRole) &&
               tokenRole == currentRole;
    }

    private static bool HasCurrentMemberRoleClaims(ClaimsPrincipal principal, User user)
    {
        var memberRoles = principal
            .FindAll(ClaimTypes.Role)
            .Select(claim => claim.Value)
            .Where(value => Enum.TryParse<MemberRole>(value, ignoreCase: true, out _))
            .ToArray();

        return user switch
        {
            Pharmacy => memberRoles.Length == 1 && string.Equals(memberRoles[0], nameof(MemberRole.PharmacyAdmin), StringComparison.OrdinalIgnoreCase),
            PharmacyEmployee employee => memberRoles.Length == 1
                && string.Equals(memberRoles[0], nameof(MemberRole.BranchEmployee), StringComparison.OrdinalIgnoreCase)
                && string.Equals(principal.FindFirstValue("parentPharmacyId"), employee.ParentPharmacyId.ToString(), StringComparison.OrdinalIgnoreCase)
                && string.Equals(principal.FindFirstValue("branchId"), employee.BranchId.ToString(), StringComparison.OrdinalIgnoreCase),
            _ => memberRoles.Length == 0
        };
    }

    private static string? GetAccessFailure(User user)
    {
        if (user.ApprovalStatus == ApprovalState.Pending)
        {
            return
                "Your account is pending approval. " +
                "Operational access is unavailable until it is approved.";
        }

        if (user.ApprovalStatus == ApprovalState.Rejected)
        {
            return
                "Your account was rejected and cannot access this resource. " +
                "Contact support for assistance.";
        }

        if (user.ApprovalStatus != ApprovalState.Approved)
        {
            return
                "Your account approval status does not allow access to this resource.";
        }

        var accountIsInactive =
            !user.IsAccountActive()
            || user is Pharmacy pharmacy && !pharmacy.IsActive
            || user is Warehouse warehouse && !warehouse.IsActive;

        if (accountIsInactive)
        {
            return
                "Your account is inactive and cannot access this resource. " +
                "Contact an administrator to reactivate it.";
        }

        return null;
    }

    private static async Task WriteFailureAsync(
        HttpContext context,
        int statusCode,
        string message)
    {
        context.Response.StatusCode = statusCode;

        await context.Response.WriteAsJsonAsync(
            ApiResponse.Failure(statusCode, message),
            cancellationToken: context.RequestAborted);
    }
}