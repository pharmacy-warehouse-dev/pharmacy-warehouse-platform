using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Patient;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.Interfaces;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<User> _userManager;
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;

    public AuthService(
        UserManager<User> userManager,
        IMapper mapper,
        IUnitOfWork unitOfWork,
        ITokenService tokenService)
    {
        _userManager = userManager;
        _mapper = mapper;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
    }

    public Task<ServiceResult<bool>> RegisterPatient(CreatePatientDto dto)
    {
        return RegisterAsync(
            dto.User,
            user => new Patient(
                user.Email!,
                user.PhoneNumber,
                user.FirstName,
                user.LastName,
                dto.Governorate,
                dto.District,
                dto.Street,
                dto.Landmark,
                dto.WhatsappPhone!,
                dto.Location.Latitude!.Value,
                dto.Location.Longitude!.Value));
    }

    public Task<ServiceResult<bool>> RegisterWarehouse(CreateWarehouseDto dto)
    {
        return RegisterAsync(
            dto.User,
            user => new Warehouse(
                user.Email!,
                user.PhoneNumber,
                user.FirstName,
                user.LastName,
                dto.Name!,
                dto.LicensePhoto,
                dto.Governorate,
                dto.Address,
                dto.OwnerPhone!,
                dto.WhatsappPhone!));
    }

    public Task<ServiceResult<bool>> RegisterPharmacy(CreatePharmacyDto dto)
    {
        return RegisterAsync(
            dto.User,
            user => new Pharmacy(
                user.Email!,
                user.PhoneNumber,
                user.FirstName,
                user.LastName,
                dto.Name!,
                dto.OwnerPhone!,
                dto.PurchasingManagerPhone!,
                dto.WhatsappPhone!,
                dto.Governorate,
                dto.DistrictOrMarkaz,
                dto.Street,
                dto.LicensePhoto,
                dto.Location.Latitude!.Value,
                dto.Location.Longitude!.Value,
                isOwner: true,
                parentPharmacyId: null));
    }

    public Task<ServiceResult<bool>> RegisterAdmin(CreateAdminDto dto)
    {
        if (!Enum.IsDefined(dto.Role))
        {
            return Task.FromResult(ServiceResult<bool>.Failure(
                "Admin role is invalid.",
                400,
                new Dictionary<string, string[]>
                {
                    ["role"] = ["Choose a valid admin role."]
                }));
        }

        return RegisterAsync(
            dto.User,
            user => new Admin(
                user.Email!,
                user.PhoneNumber,
                user.FirstName,
                user.LastName,
                dto.Role));
    }

    public async Task<ServiceResult<LoginResponseDto>> Login(LoginRequestDto loginDto)
    {
        var user = await _userManager.FindByEmailAsync(loginDto.EmailOrPhone!) ?? await _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == loginDto.EmailOrPhone);
        if (user == null || !await _userManager.CheckPasswordAsync(user, loginDto.Password!))
        {
            return ServiceResult<LoginResponseDto>.Failure(
                "Invalid email or phone or password.",
                401,
                new Dictionary<string, string[]> { ["login"] = ["Invalid email or phone or password."] });
        }

        if (!user.IsAccountActive())
        {
            return ServiceResult<LoginResponseDto>.Failure(
                "The account is pending approval or inactive.",
                403,
                new Dictionary<string, string[]>
                {
                    ["account"] = ["The account is pending approval or inactive."]
                });
        }

        var data = _mapper.Map<ResponseUserDto>(user);
        var tokens = _tokenService.GenerateTokens(user);
        await _unitOfWork.RefreshTokens.AddAsync(tokens.RefreshToken);
        await _unitOfWork.SaveChangesAsync();

        var response = new LoginResponseDto
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken.Token,
            AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
            User = data
        };

        return ServiceResult<LoginResponseDto>.Success(
            response,
            "Login successful.",
            200);
    }
    public async Task<ServiceResult<RefreshTokenResponseDto>> Refresh(RefreshTokenRequestDto refreshTokenDto)
    {
        var refreshToken = await _unitOfWork.RefreshTokens.GetByTokenAsync(refreshTokenDto.RefreshToken);
        if (refreshToken == null ||
            refreshToken.IsUsed ||
            refreshToken.IsRevoked ||
            refreshToken.ExpiryDate <= DateTime.UtcNow)
        {
            return ServiceResult<RefreshTokenResponseDto>.Failure(
                "Refresh token is invalid or expired.",
                401,
                new Dictionary<string, string[]>
                {
                    ["refreshToken"] = ["Refresh token is invalid or expired."]
                });
        }

        var user = await _userManager.FindByIdAsync(refreshToken.UserId.ToString());
        if (user == null || !user.IsAccountActive())
        {
            return ServiceResult<RefreshTokenResponseDto>.Failure(
                "The account associated with this refresh token is unavailable.",
                401,
                new Dictionary<string, string[]>
                {
                    ["refreshToken"] = ["The account associated with this refresh token is unavailable."]
                });
        }

        var accessToken = _tokenService.GenerateAccessToken(user);
        var response = new RefreshTokenResponseDto
        {
            AccessToken = accessToken.AccessToken,
            AccessTokenExpiresAtUtc = accessToken.AccessTokenExpiresAtUtc
        };

        return ServiceResult<RefreshTokenResponseDto>.Success(
            response,
            "Access token refreshed successfully.");
    }

    public async Task<ServiceResult<bool>> Logout(LogoutDto logoutDto)
    {
        var refreshToken = await _unitOfWork.RefreshTokens.GetByTokenAsync(logoutDto.RefreshToken);
        if (refreshToken == null || refreshToken.IsRevoked || refreshToken.ExpiryDate <= DateTime.UtcNow)
        {
            return ServiceResult<bool>.Failure(
                "Refresh token is invalid or expired.",
                401,
                new Dictionary<string, string[]>
                {
                    ["refreshToken"] = ["Refresh token is invalid or expired."]
                });
        }

        refreshToken.IsRevoked = true;
        _unitOfWork.RefreshTokens.Update(refreshToken);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<bool>.Success(true, "Logout successful.", 204);
    }

    private async Task<ServiceResult<bool>> RegisterAsync<TUser>(
        UserRequestDto userDto,
        Func<UserRequestDto, TUser> createUser)
        where TUser : User
    {
        var phoneNumber = userDto.PhoneNumber.Trim();
        var phoneNumberExists = await _userManager.Users
            .AsNoTracking()
            .AnyAsync(existing => existing.PhoneNumber == phoneNumber);

        if (phoneNumberExists)
        {
            return ServiceResult<bool>.Failure(
                "Phone number is already in use.",
                409,
                new Dictionary<string, string[]>
                {
                    ["phoneNumber"] = ["Phone number is already in use."]
                });
        }

        var user = createUser(userDto);
        IdentityResult identityResult;
        try
        {
            identityResult = await _userManager.CreateAsync(user, userDto.Password);
        }
        catch (DbUpdateException exception)
        {
            if (exception.InnerException is not PostgresException postgresException ||
                postgresException.SqlState != PostgresErrorCodes.UniqueViolation)
            {
                throw;
            }

            var duplicateField = postgresException.ConstraintName switch
            {
                "IX_AspNetUsers_PhoneNumber" => "phoneNumber",
                "EmailIndex" or "UserNameIndex" => "email",
                _ => null
            };

            if (duplicateField is null)
                throw;

            var message = duplicateField == "phoneNumber"
                ? "Phone number is already in use."
                : "Email is already in use.";

            return ServiceResult<bool>.Failure(
                message,
                409,
                new Dictionary<string, string[]>
                {
                    [duplicateField] = [message]
                });
        }

        if (!identityResult.Succeeded)
        {
            var errors = identityResult.Errors
                .GroupBy(error => GetIdentityErrorField(error.Code))
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Description).ToArray());

            var hasDuplicate = identityResult.Errors.Any(error =>
                error.Code is "DuplicateEmail" or "DuplicateUserName");

            return ServiceResult<bool>.Failure(
                hasDuplicate
                ? "Email is already in use."
                    : "Account creation failed.",
                hasDuplicate ? 409 : 400,
                errors);
        }

        return ServiceResult<bool>.Success(
            true,
            "Account created successfully.",
            201);
    }

    private static string GetIdentityErrorField(string code)
    {
        if (code is "DuplicateEmail" or "InvalidEmail")
            return "email";

        if (code is "DuplicateUserName" or "InvalidUserName")
            return "email";

        if (code.StartsWith("Password", StringComparison.Ordinal))
            return "password";

        return "account";
    }

}
