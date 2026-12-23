using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Patient;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Warehouse;

namespace Pharmacy_Warehouse_Application.Interfaces.Authentication;

public interface IAuthService
{
    Task<ServiceResult<bool>> RegisterPatient(CreatePatientDto dto);
    Task<ServiceResult<bool>> UpdatePatientProfile(UpdatePatientProfileDto dto);
    Task<ServiceResult<bool>> UpdatePatientLocation(GeoPointDto location);
    Task<ServiceResult<bool>> RegisterWarehouse(CreateWarehouseDto dto, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> RegisterPharmacy(CreatePharmacyDto dto);
    Task<ServiceResult<bool>> RegisterAdmin(CreateAdminDto dto);
    Task<ServiceResult<CurrentUserResponseDto>> GetMe(Guid userId);
    Task<ServiceResult<LoginResponseDto>> Login(LoginRequestDto loginDto);
    Task<ServiceResult<RefreshTokenResponseDto>> Refresh(RefreshTokenRequestDto refreshTokenDto);
    Task<ServiceResult<bool>> Logout(LogoutDto logoutDto);
}
