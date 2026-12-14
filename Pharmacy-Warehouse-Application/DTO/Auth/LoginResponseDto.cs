using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Auth
{
    public sealed class LoginResponseDto
    {
        public string AccessToken { get; init; } = string.Empty;
        public string RefreshToken { get; init; } = string.Empty;
        public DateTime AccessTokenExpiresAtUtc { get; init; }
        public ResponseUserDto User { get; init; } = null!;
        public IReadOnlyCollection<string> Permissions { get; init; }
          = Array.Empty<string>();

    }
}
