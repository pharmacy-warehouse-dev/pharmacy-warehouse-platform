using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.Interfaces;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;

    public AuthService(
        IPasswordHasher<User> passwordHasher,
        IMapper mapper,
        IUnitOfWork unitOfWork,
        ITokenService tokenService)
    {
        _passwordHasher = passwordHasher;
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

        var email = userDto.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();

        var emailExists = await _unitOfWork.Users.AnyAsync(
            user => user.NormalizedEmail == normalizedEmail);

        if (emailExists)
        {
            return ServiceResult<ResponseUserDto>.Failure(
                "An account with this email already exists.",
                409,
                new Dictionary<string, string[]>
                {
                    ["email"] = ["An account with this email already exists."]
                });
        }

        var userName = userDto.UserName.Trim();

        var newUser = User.Create(
            userName,
            email,
            userDto.PhoneNumber.Trim(),
            userDto.FirstName.Trim(),
            userDto.LastName.Trim(),
            userDto.AccountType);

        // UserManager used to fill the normalized columns and the password hash.
        // It is not registered anymore, so the service does both itself.
        newUser.NormalizedUserName = userName.ToUpperInvariant();
        newUser.NormalizedEmail = normalizedEmail;
        newUser.PasswordHash = _passwordHasher.HashPassword(newUser, userDto.Password);

        await _unitOfWork.Users.AddAsync(newUser);
        await _unitOfWork.SaveChangesAsync();

        var response = _mapper.Map<ResponseUserDto>(newUser);
        return ServiceResult<ResponseUserDto>.Success(
            response,
            "Account created successfully.",
            201);
    }

    public async Task<ServiceResult<LoginResponseDto>> Login(LoginRequestDto loginDto)
    {
        var identifier = loginDto.EmailOrPhone.Trim();
        var normalizedEmail = identifier.ToUpperInvariant();

        var user = await _unitOfWork.Users.FirstOrDefaultAsync(
            candidate => candidate.NormalizedEmail == normalizedEmail ||
                         candidate.PhoneNumber == identifier);

        if (user is null ||
            string.IsNullOrEmpty(user.PasswordHash) ||
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, loginDto.Password)
                == PasswordVerificationResult.Failed)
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
}
