using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.Interfaces;
using pharmacy_warehouse_Domain.Enums.UserEnums;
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

    public async Task<ServiceResult<ResponseUserDto>> Register(UserRequestDto userDto)
    {
        if (!Enum.IsDefined(typeof(AccountType), userDto.AccountType) ||
            userDto.AccountType == AccountType.Admin)
        {
            return ServiceResult<ResponseUserDto>.Failure(
                "This account type cannot be used for public registration.",
                400,
                new Dictionary<string, string[]>
                {
                    ["accountType"] = ["Choose Patient, Pharmacy, or Warehouse."]
                });
        }

        var exUser = await _userManager.FindByEmailAsync(userDto.Email!);
        if (exUser != null)
        {
            return ServiceResult<ResponseUserDto>.Failure(
                "An account with this email already exists.",
                409,
                new Dictionary<string, string[]>
                {
                    ["email"] = ["An account with this email already exists."]
                });
        }

        var newUser = User.Create(
            userDto.UserName.Trim(),
            userDto.Email!.Trim(),
            userDto.PhoneNumber.Trim(),
            userDto.FirstName.Trim(),
            userDto.LastName.Trim(),
            userDto.AccountType);

        var result = await _userManager.CreateAsync(newUser, userDto.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .Select(error => error.Description)
                .ToArray();

            return ServiceResult<ResponseUserDto>.Failure(
                "Account creation failed.",
                400,
                new Dictionary<string, string[]> { ["account"] = errors });
        }

        var response = _mapper.Map<ResponseUserDto>(newUser);
        return ServiceResult<ResponseUserDto>.Success(
            response,
            "Account created successfully.",
            201);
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
}
