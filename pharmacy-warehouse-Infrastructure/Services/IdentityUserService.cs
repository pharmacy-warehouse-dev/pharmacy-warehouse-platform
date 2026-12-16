using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Services;

public sealed class IdentityUserService : IIdentityUserService
{
    private readonly UserManager<User> _userManager;

    public IdentityUserService(UserManager<User> userManager)
    {
        _userManager = userManager;
    }

    public async Task<User?> FindByEmailOrPhoneAsync(string emailOrPhone)
    {
        return await _userManager.FindByEmailAsync(emailOrPhone)
            ?? await _userManager.Users.FirstOrDefaultAsync(user => user.PhoneNumber == emailOrPhone);
    }

    public Task<User?> FindByIdAsync(Guid userId)
    {
        return _userManager.FindByIdAsync(userId.ToString());
    }

    public Task<bool> CheckPasswordAsync(User user, string password)
    {
        return _userManager.CheckPasswordAsync(user, password);
    }

    public async Task<UserCreationResult> CreateAsync(User user, string password)
    {
        var phoneNumber = user.PhoneNumber!.Trim();
        var phoneNumberExists = await _userManager.Users
            .AsNoTracking()
            .AnyAsync(existing => existing.PhoneNumber == phoneNumber);

        if (phoneNumberExists)
        {
            return UserCreationResult.Failed(
                UserCreationFailure.DuplicatePhone,
                new Dictionary<string, string[]>
                {
                    ["phoneNumber"] = ["Phone number is already in use."]
                });
        }

        IdentityResult identityResult;
        try
        {
            identityResult = await _userManager.CreateAsync(user, password);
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

            var failure = duplicateField == "phoneNumber"
                ? UserCreationFailure.DuplicatePhone
                : UserCreationFailure.DuplicateEmail;

            return UserCreationResult.Failed(
                failure,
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

            return UserCreationResult.Failed(
                hasDuplicate ? UserCreationFailure.DuplicateEmail : UserCreationFailure.Validation,
                errors);
        }

        return UserCreationResult.Success();
    }

    private static string GetIdentityErrorField(string code)
    {
        if (code is "DuplicateEmail" or "InvalidEmail" or "DuplicateUserName" or "InvalidUserName")
            return "email";

        if (code.StartsWith("Password", StringComparison.Ordinal))
            return "password";

        return "account";
    }
}
