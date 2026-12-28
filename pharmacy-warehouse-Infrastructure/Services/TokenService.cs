using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.Security;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using pharmacy_warehouse_Infrastructure.Options;

namespace pharmacy_warehouse_Infrastructure.Services;

public sealed class TokenService : ITokenService
{
    private readonly JwtOptions _jwtOptions;

    public TokenService(IOptions<JwtOptions> jwtOptions)
    {
        _jwtOptions = jwtOptions.Value;
    }

    public GeneratedTokens GenerateTokens(User user)
    {
        var accessToken = GenerateAccessToken(user);
        var now = DateTime.UtcNow;
        var refreshToken = new RefreshToken
        {
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
            JwtId = accessToken.JwtId,
            IsUsed = false,
            IsRevoked = false,
            AddedDate = now,
            ExpiryDate = now.AddMonths(_jwtOptions.RefreshTokenExpiresInMonths),
            UserId = user.Id
        };

        return new GeneratedTokens(
            accessToken.AccessToken,
            accessToken.AccessTokenExpiresAtUtc,
            refreshToken);
    }

    public GeneratedAccessToken GenerateAccessToken(User user)
    {
        var jti = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;
        var accessTokenExpiresAtUtc = now.AddMinutes(_jwtOptions.JwtExpiresInMinutes);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Role, user.AccountType.ToString()),
            new(JwtRegisteredClaimNames.Jti, jti)
        };

        if (user is Admin admin)
        {
            claims.Add(new Claim(ClaimTypes.Role, admin.Role.ToString()));
        }

        if (user is Pharmacy)
        {
            claims.Add(new Claim(ClaimTypes.Role, nameof(MemberRole.PharmacyAdmin)));
        }

        if (user is PharmacyEmployee employee)
        {
            claims.Add(new Claim(ClaimTypes.Role, nameof(MemberRole.BranchEmployee)));
            claims.Add(new Claim("parentPharmacyId", employee.ParentPharmacyId.ToString()));
            claims.Add(new Claim("branchId", employee.BranchId.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(user.UserName))
        {
            claims.Add(new Claim(ClaimTypes.Name, user.UserName));
        }

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));
        var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: accessTokenExpiresAtUtc,
            signingCredentials: signingCredentials);
        var token = new JwtSecurityTokenHandler().WriteToken(jwt);

        return new GeneratedAccessToken(token, jwt.ValidTo, jti);
    }
}
