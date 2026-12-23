using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Auth;

public  class ResponseUserDto
{
    public Guid Id { get; init; }
    public int PublicId { get; init; }

    public string UserName { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string PhoneNumber { get; init; } = string.Empty;
    public string Email { get; init; }= string.Empty;
    public UserType AccountType { get; init; }
    public ApprovalState ApprovalStatus { get; init; }
    public bool IsActiveUser { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DateTime? ReviewedAt { get; init; }
}
