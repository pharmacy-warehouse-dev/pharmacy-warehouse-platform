using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Auth;

namespace Pharmacy_Warehouse_Application.Interfaces
{
    public interface IAuthService
    {
        public Task<ServiceResult<ResponseUserDto>> Register(UserRequestDto userDto);
        public Task<ServiceResult<LoginResponseDto>> Login(LoginRequestDto loginDto);
        public Task<ServiceResult<RefreshTokenResponseDto>> Refresh(RefreshTokenRequestDto refreshTokenDto);
        public Task<ServiceResult<bool>> Logout(LogoutDto logoutDto);
    }
}

