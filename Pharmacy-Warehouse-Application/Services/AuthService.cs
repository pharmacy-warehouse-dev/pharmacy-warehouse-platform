using AutoMapper;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Patient;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Enums;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.Security;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IIdentityUserService _identityUsers;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly IImageStorageService _imageStorage;

    public AuthService(IIdentityUserService identityUsers, ICurrentUserService currentUser,
        IMapper mapper,
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IImageStorageService imageStorage)
    {
        _identityUsers = identityUsers;
        _currentUser = currentUser;
        _mapper = mapper;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _imageStorage = imageStorage;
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

    public async Task<ServiceResult<bool>> UpdatePatientProfile(UpdatePatientProfileDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        if (!TryGetCurrentUserId(out var patientId))
            return ServiceResult<bool>.Failure("Authentication is required.", 401);

        var user = await _identityUsers.FindByIdAsync(patientId);
        if (user is null)
        {
            return ServiceResult<bool>.Failure("Patient account was not found.", 404);
        }

        if (user is not Patient patient)
        {
            return ServiceResult<bool>.Failure("Only patient accounts can update a patient profile.", 403);
        }

        patient.ChangeName(dto.User.FirstName, dto.User.LastName);
        patient.ChangeContactInfo(dto.User.Email!, dto.User.PhoneNumber!);
        patient.UpdateProfile(dto.Governorate, dto.District, dto.Street, dto.Landmark);

        if (!string.IsNullOrWhiteSpace(dto.WhatsappPhone))
            patient.ChangeWhatsappPhone(dto.WhatsappPhone);

        patient.SetGpsLocation(dto.Location.Latitude!.Value, dto.Location.Longitude!.Value);

        return await SavePatientChangesAsync(patient, "Patient profile updated successfully.");
    }

    public async Task<ServiceResult<bool>> UpdatePatientLocation(GeoPointDto location)
    {
        ArgumentNullException.ThrowIfNull(location);

        if (!TryGetCurrentUserId(out var patientId))
            return ServiceResult<bool>.Failure("Authentication is required.", 401);

        var user = await _identityUsers.FindByIdAsync(patientId);
        if (user is null)
            return ServiceResult<bool>.Failure("Patient account was not found.", 404);

        if (user is not Patient patient)
            return ServiceResult<bool>.Failure("Only patient accounts can update a patient location.", 403);

        patient.SetGpsLocation(location.Latitude!.Value, location.Longitude!.Value);
        return await SavePatientChangesAsync(patient, "Patient location updated successfully.");
    }

    public async Task<ServiceResult<bool>> RegisterWarehouse(CreateWarehouseDto dto, CancellationToken cancellationToken = default)
    {
        if (dto?.LicensePhoto is null)
            return ServiceResult<bool>.Failure("Warehouse license photo is required.", 400);

        string? licensePhotoKey = null;
        try
        {
            try
            {
                licensePhotoKey = await _imageStorage.UploadPrescriptionAsync(dto.LicensePhoto, cancellationToken);
            }
            catch (InvalidDataException exception)
            {
                return ServiceResult<bool>.Failure(
                    "License photo validation failed.", 400,
                    new Dictionary<string, string[]> { ["licensePhoto"] = [exception.Message] });
            }
            var existingWarehouse = await FindRejectedWarehouseAsync(dto.User);
            var previousLicensePhotoKey = existingWarehouse?.LicensePhoto;

            var result = await RegisterAsync(
                dto.User,
                user => new Warehouse(user.Email!, user.PhoneNumber, user.FirstName, user.LastName, dto.Name!, licensePhotoKey, dto.Governorate, dto.Address, dto.OwnerPhone!, dto.WhatsappPhone!),
                warehouse => warehouse.Resubmit(dto.Name!, licensePhotoKey, dto.Governorate, dto.Address, dto.OwnerPhone!, dto.WhatsappPhone!));

            if (!result.Succeeded)
                await CleanupLicensePhotoAsync(licensePhotoKey);
            else if (!string.IsNullOrWhiteSpace(previousLicensePhotoKey) &&
                     !string.Equals(previousLicensePhotoKey, licensePhotoKey, StringComparison.Ordinal))
                await CleanupLicensePhotoAsync(previousLicensePhotoKey);

            return result;
        }
        catch
        {
            await CleanupLicensePhotoAsync(licensePhotoKey);
            throw;
        }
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
                dto.Location.Longitude!.Value),
            pharmacy => pharmacy.Resubmit(
                dto.Name!,
                dto.OwnerPhone!,
                dto.PurchasingManagerPhone!,
                dto.WhatsappPhone!,
                dto.Governorate,
                dto.DistrictOrMarkaz,
                dto.Street,
                dto.LicensePhoto,
                dto.Location.Latitude!.Value,
                dto.Location.Longitude!.Value));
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
                dto.Role),
            admin => admin.Resubmit(dto.Role));
    }

    public async Task<ServiceResult<CurrentUserResponseDto>> GetMe(Guid userId)
    {
        var user = await _identityUsers.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult<CurrentUserResponseDto>.Failure(
                "User account was not found.",
                404);
        }

        var response = new CurrentUserResponseDto
        {
            User = _mapper.Map<ResponseUserDto>(user)
        };

        switch (user)
        {
            case Patient patient:
                response.Patient = new PatientCurrentUserDetailsDto
                {
                    WhatsappPhone = patient.WhatsappPhone,
                    Governorate = patient.Governorate,
                    District = patient.District,
                    Street = patient.Street,
                    Landmark = patient.Landmark,
                    Location = new GeoPointDto
                    {
                        Latitude = patient.GpsLocation.Y,
                        Longitude = patient.GpsLocation.X
                    }
                };
                break;

            case Pharmacy pharmacy:
                response.Pharmacy = new PharmacyCurrentUserDetailsDto
                {
                    Name = pharmacy.Name,
                    OwnerPhone = pharmacy.OwnerPhone,
                    PurchasingManagerPhone = pharmacy.PurchasingManagerPhone,
                    WhatsappPhone = pharmacy.WhatsappPhone,
                    Governorate = pharmacy.Governorate,
                    DistrictOrMarkaz = pharmacy.DistrictOrMarkaz,
                    Street = pharmacy.Street,
                    LicensePhoto = pharmacy.LicensePhoto,
                    Location = new GeoPointDto
                    {
                        Latitude = pharmacy.LocationPin.Y,
                        Longitude = pharmacy.LocationPin.X
                    },
                    IsActive = pharmacy.IsActive,
                    CreditEligible = pharmacy.CreditEligible,
                    ReviewedByAdminId = pharmacy.ReviewedByAdminId,
                    ReviewedAt = pharmacy.ReviewedAt,
                    RejectionReason = pharmacy.RejectionReason,
                    DeactivationReason = pharmacy.DeactivationReason
                };
                break;

            case PharmacyEmployee employee:
                response.PharmacyEmployee = new PharmacyEmployeeCurrentUserDetailsDto
                {
                    Role = MemberRole.BranchEmployee,
                    ParentPharmacyId = employee.ParentPharmacyId,
                    BranchId = employee.BranchId,
                    DeactivationReason = employee.DeactivationReason
                };
                break;

            case Warehouse warehouse:
                response.Warehouse = new WarehouseCurrentUserDetailsDto
                {
                    Name = warehouse.Name,
                    LicensePhoto = warehouse.LicensePhoto,
                    Governorate = warehouse.Governorate,
                    Address = warehouse.Address,
                    OwnerPhone = warehouse.OwnerPhone,
                    WhatsappPhone = warehouse.WhatsappPhone,
                    IsActive = warehouse.IsActive,
                    SearchVisible = warehouse.SearchVisible,
                    CanReceiveOrders = warehouse.CanReceiveOrders,
                    CreditPurchaseEnabled = warehouse.CreditPurchaseEnabled,
                    CommissionPercentage = warehouse.CommissionPercentage,
                    MinOrderAmount = warehouse.MinOrderAmount,
                    RejectionReason = warehouse.RejectionReason,
                    DeactivationReason = warehouse.DeactivationReason
                };
                break;

            case Admin admin:
                response.Admin = new AdminCurrentUserDetailsDto
                {
                    Role = admin.Role,
                    ReviewedByAdminId = admin.ReviewedByAdminId,
                    RejectionReason = admin.RejectionReason,
                    DeactivationReason = admin.DeactivationReason,
                    ReviewedAt = admin.ReviewedAt
                };
                break;

            default:
                return ServiceResult<CurrentUserResponseDto>.Failure(
                    "User account type is not supported.",
                    500);
        }

        return ServiceResult<CurrentUserResponseDto>.Success(
            response,
            "Current user retrieved successfully.");
    }

    public async Task<ServiceResult<LoginResponseDto>> Login(LoginRequestDto loginDto)
    {
        var user = await _identityUsers.FindByEmailOrPhoneAsync(loginDto.EmailOrPhone!);
        if (user is null || !await _identityUsers.CheckPasswordAsync(user, loginDto.Password!))
        {
            return ServiceResult<LoginResponseDto>.Failure(
                "Invalid email or phone or password.",
                401,
                new Dictionary<string, string[]>
                {
                    ["login"] = ["Invalid email or phone or password."]
                });
        }

        var accountAccessFailure = GetAccountAccessFailure(user);
        if (accountAccessFailure is not null)
        {
            return ServiceResult<LoginResponseDto>.Failure(
                accountAccessFailure,
                403,
                new Dictionary<string, string[]>
                {
                    ["account"] = [accountAccessFailure]
                });
        }

        var responseUser = _mapper.Map<ResponseUserDto>(user);
        var tokens = _tokenService.GenerateTokens(user);
        await _unitOfWork.RefreshTokens.AddAsync(tokens.RefreshToken);
        await _unitOfWork.SaveChangesAsync();

        var response = new LoginResponseDto
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken.Token,
            AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
            User = responseUser
        };

        return ServiceResult<LoginResponseDto>.Success(response, "Login successful.");
    }

    public async Task<ServiceResult<RefreshTokenResponseDto>> Refresh(RefreshTokenRequestDto refreshTokenDto)
    {
        var refreshToken = await _unitOfWork.RefreshTokens.GetByTokenAsync(refreshTokenDto.RefreshToken);
        if (refreshToken is null ||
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

        var user = await _identityUsers.FindByIdAsync(refreshToken.UserId);
        if (user is null)
        {
            return ServiceResult<RefreshTokenResponseDto>.Failure(
                "The account associated with this refresh token was not found.",
                401,
                new Dictionary<string, string[]>
                {
                    ["refreshToken"] = ["The account associated with this refresh token was not found."]
                });
        }

        var accountAccessFailure = GetAccountAccessFailure(user);
        if (accountAccessFailure is not null)
        {
            return ServiceResult<RefreshTokenResponseDto>.Failure(
                accountAccessFailure,
                403,
                new Dictionary<string, string[]>
                {
                    ["account"] = [accountAccessFailure]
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
        if (refreshToken is null ||
            refreshToken.IsRevoked ||
            refreshToken.ExpiryDate <= DateTime.UtcNow)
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
    private bool TryGetCurrentUserId(out Guid userId)
    {
        userId = _currentUser.UserId ?? Guid.Empty;
        return _currentUser.IsAuthenticated && userId != Guid.Empty;
    }

    private static string? GetAccountAccessFailure(User user)
    {
        if (user.ApprovalStatus == ApprovalState.Rejected)
            return "This account was rejected and cannot sign in. Contact support for assistance.";

        if (user.ApprovalStatus == ApprovalState.Pending)
            return null;

        if (user.ApprovalStatus != ApprovalState.Approved)
            return "This account cannot sign in because its approval status is unavailable.";

        var accountIsInactive = !user.IsAccountActive()
            || user is Pharmacy pharmacy && !pharmacy.IsActive
            || user is Warehouse warehouse && !warehouse.IsActive;

        return accountIsInactive
            ? "This account is inactive and cannot sign in. Contact an administrator to reactivate it."
            : null;
    }

    private async Task<ServiceResult<bool>> SavePatientChangesAsync(Patient patient, string successMessage)
    {
        var updateResult = await _identityUsers.UpdateAsync(patient);
        if (!updateResult.Succeeded)
        {
            var (message, statusCode) = updateResult.Failure switch
            {
                IdentityUserOperationFailure.DuplicateEmail => ("Email is already in use.", 409),
                IdentityUserOperationFailure.DuplicatePhone => ("Phone number is already in use.", 409),
                _ => ("Patient profile update failed.", 400)
            };

            return ServiceResult<bool>.Failure(message, statusCode, updateResult.Errors);
        }

        return ServiceResult<bool>.Success(true, successMessage);
    }

    private async Task<Warehouse?> FindRejectedWarehouseAsync(UserRequestDto userDto)
    {
        var emailMatch = await _identityUsers.FindByEmailAsync(userDto.Email!);
        var phoneMatch = await _identityUsers.FindByPhoneAsync(userDto.PhoneNumber);
        var match = emailMatch ?? phoneMatch;

        return match is Warehouse warehouse &&
               warehouse.ApprovalStatus == ApprovalState.Rejected &&
               (emailMatch is null || phoneMatch is null || emailMatch.Id == phoneMatch.Id)
            ? warehouse
            : null;
    }

    private async Task<ServiceResult<bool>> RegisterAsync<TUser>(
        UserRequestDto userDto,
        Func<UserRequestDto, TUser> createUser,
        Action<TUser>? resubmitUser = null)
        where TUser : User
    {
        var emailMatch = await _identityUsers.FindByEmailAsync(userDto.Email!);
        var phoneMatch = await _identityUsers.FindByPhoneAsync(userDto.PhoneNumber);

        if (emailMatch is not null && phoneMatch is not null && emailMatch.Id != phoneMatch.Id)
        {
            return ServiceResult<bool>.Failure(
                "Email is already in use.",
                409,
                new Dictionary<string, string[]>
                {
                    ["email"] = ["Email is already in use."]
                });
        }

        var existingUser = emailMatch ?? phoneMatch;
        if (existingUser is not null)
        {
            var duplicateField = emailMatch is not null ? "email" : "phoneNumber";
            var duplicateMessage = emailMatch is not null
                ? "Email is already in use."
                : "Phone number is already in use.";

            if (resubmitUser is null ||
                existingUser is not TUser rejectedUser ||
                rejectedUser.ApprovalStatus != ApprovalState.Rejected)
            {
                return ServiceResult<bool>.Failure(
                    duplicateMessage,
                    409,
                    new Dictionary<string, string[]>
                    {
                        [duplicateField] = [duplicateMessage]
                    });
            }

            rejectedUser.ChangeName(userDto.FirstName, userDto.LastName);
            rejectedUser.ChangeContactInfo(userDto.Email!, userDto.PhoneNumber);
            resubmitUser(rejectedUser);

            var passwordResult = await _identityUsers.ResetPasswordAsync(rejectedUser, userDto.Password);
            if (!passwordResult.Succeeded)
            {
                return ServiceResult<bool>.Failure(
                    "Account creation failed.",
                    400,
                    passwordResult.Errors);
            }

            var updateResult = await _identityUsers.UpdateAsync(rejectedUser);
            if (!updateResult.Succeeded)
            {
                var (updateMessage, updateStatusCode) = updateResult.Failure switch
                {
                    IdentityUserOperationFailure.DuplicateEmail => ("Email is already in use.", 409),
                    IdentityUserOperationFailure.DuplicatePhone => ("Phone number is already in use.", 409),
                    _ => ("Account creation failed.", 400)
                };

                return ServiceResult<bool>.Failure(updateMessage, updateStatusCode, updateResult.Errors);
            }

            await _unitOfWork.RefreshTokens.RevokeAllForUserAsync(rejectedUser.Id);
            await _unitOfWork.SaveChangesAsync();

            return ServiceResult<bool>.Success(
                true,
                "Account resubmitted successfully.",
                201);
        }

        var user = createUser(userDto);
        var creationResult = await _identityUsers.CreateAsync(user, userDto.Password);

        if (!creationResult.Succeeded)
        {
            var (message, statusCode) = creationResult.Failure switch
            {
                IdentityUserOperationFailure.DuplicateEmail => ("Email is already in use.", 409),
                IdentityUserOperationFailure.DuplicatePhone => ("Phone number is already in use.", 409),
                _ => ("Account creation failed.", 400)
            };

            return ServiceResult<bool>.Failure(message, statusCode, creationResult.Errors);
        }

        return ServiceResult<bool>.Success(
            true,
            "Account created successfully.",
            201);
    }

    private async Task CleanupLicensePhotoAsync(string? storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            return;

        try
        {
            await _imageStorage.DeleteAsync(storageKey, CancellationToken.None);
        }
        catch
        {
            // Cleanup must not hide the original registration failure.
        }
    }
}
