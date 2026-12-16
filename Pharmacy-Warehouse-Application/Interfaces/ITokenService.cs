using Pharmacy_Warehouse_Application.Common;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Interfaces;

public interface ITokenService
{
    GeneratedTokens GenerateTokens(User user);
    GeneratedAccessToken GenerateAccessToken(User user);
}
