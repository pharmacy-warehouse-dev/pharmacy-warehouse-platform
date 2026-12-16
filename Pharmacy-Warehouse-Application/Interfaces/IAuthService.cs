using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Patient;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.Warehouse;

namespace Pharmacy_Warehouse_Application.Interfaces
{
    public interface IAuthService
    {
        public Task<ServiceResult<bool>> RegisterPatient(CreatePatientDto dto);
        public Task<ServiceResult<bool>> RegisterWarehouse(CreateWarehouseDto dto);
        public Task<ServiceResult<bool>> RegisterPharmacy(CreatePharmacyDto dto);
        public Task<ServiceResult<bool>> RegisterAdmin(CreateAdminDto dto);
        public Task<ServiceResult<LoginResponseDto>> Login(LoginRequestDto loginDto);
        public Task<ServiceResult<RefreshTokenResponseDto>> Refresh(RefreshTokenRequestDto refreshTokenDto);
        public Task<ServiceResult<bool>> Logout(LogoutDto logoutDto);
    }
}

