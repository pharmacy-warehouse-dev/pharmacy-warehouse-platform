using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Common;

public sealed record GeneratedTokens(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    RefreshToken RefreshToken);
