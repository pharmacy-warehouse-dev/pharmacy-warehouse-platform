namespace Pharmacy_Warehouse_Application.Common;

public sealed record GeneratedAccessToken(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string JwtId);
