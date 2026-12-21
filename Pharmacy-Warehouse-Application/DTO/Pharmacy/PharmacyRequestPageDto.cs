namespace Pharmacy_Warehouse_Application.DTO.Pharmacy;

public sealed class PharmacyRequestPageDto
{
    public IReadOnlyList<PharmacyRequestListItemDto> Items { get; init; } = [];
    public int PageNumber { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
