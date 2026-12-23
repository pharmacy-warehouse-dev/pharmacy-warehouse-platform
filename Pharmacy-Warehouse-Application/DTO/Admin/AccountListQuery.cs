using System.ComponentModel.DataAnnotations;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AccountListQuery
{
    public ApprovalState? Status { get; init; }
    public string? Governorate { get; init; }
    public string? Search { get; init; }
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
