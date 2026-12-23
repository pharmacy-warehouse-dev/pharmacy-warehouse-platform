using Pharmacy_Warehouse_Application.Common;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Interfaces.Authentication;

public interface IIdentityUserService
{
    Task<User?> FindByEmailOrPhoneAsync(string emailOrPhone);

    Task<User?> FindByIdAsync(Guid userId);

    Task<User?> FindByEmailAsync(string email);

    Task<User?> FindByPhoneAsync(string phoneNumber);

    Task<UserProfileUpdateResult> ResetPasswordAsync(User user, string newPassword);

    Task<bool> CheckPasswordAsync(User user, string password);

    Task<UserCreationResult> CreateAsync(User user, string password);
    Task<UserProfileUpdateResult> UpdateAsync(User user);
}
