namespace Pharmacy_Warehouse_Application.DTO.Auth;

public sealed class RefreshTokenResponseDto
{
    public string AccessToken { get; init; } = string.Empty;

    public DateTime AccessTokenExpiresAtUtc { get; init; }
}
