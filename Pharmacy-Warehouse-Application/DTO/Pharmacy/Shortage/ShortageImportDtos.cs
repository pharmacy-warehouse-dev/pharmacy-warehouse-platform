using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy.Shortage;

public sealed class ShortageImportLineDto
{
    public int RowNumber { get; init; }
    public string? RawName { get; init; }
    public string? RawBarcode { get; init; }
    public int Quantity { get; init; }
    public bool QuantityDefaulted { get; init; }
    public int MergedDuplicateRows { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<ShortageMatchCandidateDto> Candidates { get; init; }
}

public sealed class ShortageMatchCandidateDto
{
    public string Barcode { get; init; }
    public string NameAr { get; init; }
    public string? NameEn { get; init; }
    public double Confidence { get; init; }
}

public sealed class ShortageImportResultDto
{
    public int TotalLines { get; init; }
    public int MatchedLines { get; init; }
    public int UnmatchedLines { get; init; }
    public int ErrorLines { get; init; }
    public IReadOnlyList<ShortageImportLineDto> Lines { get; init; }
}

public sealed class ConfirmShortageImportRequestDto
{
    [Required]
    [MinLength(1)]
    public List<ConfirmShortageLineDto> Lines { get; init; }
}

public sealed class ConfirmShortageLineDto
{
    [Required]
    [StringLength(64, MinimumLength = 1)]
    public string Barcode { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}

public sealed class ConfirmShortageImportResultDto
{
    public int AddedLines { get; init; }
    public int NotAddedLines { get; init; }
    public IReadOnlyList<ConfirmShortageLineResultDto> Lines { get; init; }
}

public sealed class ConfirmShortageLineResultDto
{
    public string Barcode { get; init; }
    public int Quantity { get; init; }
    public bool Added { get; init; }
    public Guid? WarehouseItemId { get; init; }
    public Guid? WarehouseId { get; init; }
    public string? WarehouseName { get; init; }
    public decimal? NetUnitPrice { get; init; }
    public string? Reason { get; init; }
}
