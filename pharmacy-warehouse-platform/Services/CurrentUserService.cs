using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace pharmacy_warehouse_platform.Services;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public string? IpAddress => _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public Guid? UserId => GetGuidClaim(ClaimTypes.NameIdentifier) ?? GetGuidClaim("sub");

    public MemberRole? MemberRole
    {
        get
        {
            var roles = _httpContextAccessor.HttpContext?.User.FindAll(ClaimTypes.Role).Select(claim => claim.Value) ?? [];
            foreach (var role in roles)
            {
                if (Enum.TryParse<MemberRole>(role, ignoreCase: true, out var memberRole))
                    return memberRole;
            }

            return null;
        }
    }

    public Guid? ParentPharmacyId => GetGuidClaim("parentPharmacyId");

    public Guid? BranchId => GetGuidClaim("branchId");

    private Guid? GetGuidClaim(string claimType)
    {
        var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(claimType);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
