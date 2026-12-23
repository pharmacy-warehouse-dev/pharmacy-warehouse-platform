using System.ComponentModel.DataAnnotations;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AdminAccountListQuery
{
    [EnumDataType(typeof(ApprovalState))]
    public ApprovalState? Status { get; init; }

    [StringLength(200)]
    public string? Search { get; init; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
