using System.Globalization;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.Pharmacy.Shortage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

// Shortage sheet import from Excel/CSV. Read lines return to the
// pharmacist for review; nothing enters the cart here. OCR and
// voice belong to the AI layer and are not built in the backend.
public sealed class ShortageImportService : IShortageImportService
{
    private const long MaxFileBytes = 5 * 1024 * 1024;
    private const int MaxLines = 500;
    private const int MaxCandidates = 3;

    // Match scoring: a typed barcode is certain, an exact
    // normalized name is near certain, a contains match is a
    // suggestion the pharmacist must confirm.
    private const double BarcodeConfidence = 1.0;
    private const double ExactNameConfidence = 0.95;
    private const double ContainsNameConfidence = 0.7;

    private static readonly string[] BarcodeHeaders = ["barcode", "الباركود", "كود", "code"];
    private static readonly string[] NameHeaders = ["name", "الاسم", "الصنف", "drug", "item", "product", "المنتج"];
    private static readonly string[] QuantityHeaders = ["quantity", "qty", "الكمية", "العدد", "amount"];

    private readonly IPharmacyAccessService _pharmacyAccess;
    private readonly ICancellableRepository<Drug> _drugRepository;
    private readonly ICancellableRepository<WarehouseItem> _itemRepository;
    private readonly ICancellableRepository<PharmacyBranch> _branchRepository;
    private readonly ICoveringWarehouseService _coveringWarehouses;
    private readonly IPharmacyCartService _cartService;
    private readonly ILogger<ShortageImportService> _logger;

    public ShortageImportService(IPharmacyAccessService pharmacyAccess,
        ICancellableRepository<Drug> drugRepository, ICancellableRepository<WarehouseItem> itemRepository,
        ICancellableRepository<PharmacyBranch> branchRepository, ICoveringWarehouseService coveringWarehouses,
        IPharmacyCartService cartService, ILogger<ShortageImportService> logger)
    {
        _pharmacyAccess = pharmacyAccess;
        _drugRepository = drugRepository;
        _itemRepository = itemRepository;
        _branchRepository = branchRepository;
        _coveringWarehouses = coveringWarehouses;
        _cartService = cartService;
        _logger = logger;
    }

    private sealed record RawLine(int RowNumber, string? Name, string? Barcode, string? QuantityText);

    public async Task<ServiceResult<ShortageImportResultDto>> ImportExcelAsync(Stream? fileStream, string? fileName, long fileLength, CancellationToken cancellationToken = default)
    {
        if (fileStream is null || fileLength == 0)
            return ServiceResult<ShortageImportResultDto>.Failure("A shortage sheet file is required.", StatusCodes.Status400BadRequest);
        if (fileLength > MaxFileBytes)
            return ServiceResult<ShortageImportResultDto>.Failure("File must not exceed 5 MB.", StatusCodes.Status400BadRequest);

        var extension = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (extension is not (".xlsx" or ".csv"))
            return ServiceResult<ShortageImportResultDto>.Failure("Only .xlsx and .csv files are supported.", StatusCodes.Status400BadRequest);

        var access = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!access.Succeeded)
            return ServiceResult<ShortageImportResultDto>.Failure(access.Message, access.StatusCode, access.Errors);

        List<RawLine> rawLines;
        try
        {
            rawLines = extension == ".csv"
                ? await ReadCsvAsync(fileStream, cancellationToken)
                : ReadXlsx(fileStream);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogWarning(exception, "Shortage sheet {FileName} could not be parsed.", fileName);
            return ServiceResult<ShortageImportResultDto>.Failure("The file could not be read as a shortage sheet.", StatusCodes.Status400BadRequest);
        }

        if (rawLines.Count == 0)
            return ServiceResult<ShortageImportResultDto>.Failure("The sheet contains no lines.", StatusCodes.Status400BadRequest);
        if (rawLines.Count > MaxLines)
            return ServiceResult<ShortageImportResultDto>.Failure($"The sheet must not exceed {MaxLines} lines.", StatusCodes.Status400BadRequest);

        var lines = new List<ShortageImportLineDto>();
        foreach (var merged in MergeDuplicates(rawLines))
        {
            cancellationToken.ThrowIfCancellationRequested();
            lines.Add(await BuildLineAsync(merged, cancellationToken));
        }

        return ServiceResult<ShortageImportResultDto>.Success(new ShortageImportResultDto
        {
            TotalLines = lines.Count,
            MatchedLines = lines.Count(line => line.Error is null && line.Candidates.Count > 0),
            UnmatchedLines = lines.Count(line => line.Error is null && line.Candidates.Count == 0),
            ErrorLines = lines.Count(line => line.Error is not null),
            Lines = lines
        }, "Shortage sheet read successfully. Review the lines before confirming.");
    }

    public async Task<ServiceResult<ConfirmShortageImportResultDto>> ConfirmImportAsync(ConfirmShortageImportRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        if (request?.Lines is null || request.Lines.Count == 0)
            return ServiceResult<ConfirmShortageImportResultDto>.Failure("At least one line is required.", StatusCodes.Status400BadRequest);
        if (request.Lines.Count > MaxLines)
            return ServiceResult<ConfirmShortageImportResultDto>.Failure($"Lines must not exceed {MaxLines}.", StatusCodes.Status400BadRequest);
        if (request.Lines.Any(line => string.IsNullOrWhiteSpace(line.Barcode) || line.Quantity < 1))
            return ServiceResult<ConfirmShortageImportResultDto>.Failure("Each line needs a barcode and a positive quantity.", StatusCodes.Status400BadRequest);

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return ServiceResult<ConfirmShortageImportResultDto>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);
        var access = accessResult.Data!;

        // Location drives which warehouses cover this cart: the
        // branch pin for an employee or an admin targeting a
        // branch, otherwise the pharmacy pin.
        var location = access.Branch?.LocationPin ?? access.Pharmacy.LocationPin;
        if (branchId is Guid targetBranchId && access.IsPharmacyAdmin)
        {
            var branch = await _branchRepository.GetByIdAsync(targetBranchId, cancellationToken);
            if (branch is null || branch.ParentPharmacyId != access.Pharmacy.Id)
                return ServiceResult<ConfirmShortageImportResultDto>.Failure("Branch was not found.", StatusCodes.Status404NotFound);
            location = branch.LocationPin;
        }

        var covering = await _coveringWarehouses.GetCoveringWarehousesAsync(location, cancellationToken);
        var coveringById = covering.ToDictionary(entry => entry.Warehouse.Id);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var results = new List<ConfirmShortageLineResultDto>();
        foreach (var line in request.Lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var barcode = line.Barcode.Trim();
            var items = await _itemRepository.ToListAsync(
                _itemRepository.Query().Where(item => item.Status == WarehouseItemStatus.Active
                    && item.Barcode == barcode
                    && (item.ExpiryDate == null || item.ExpiryDate >= today)),
                cancellationToken);

            // Best current offer: lowest net price after the cash
            // tier discount, then highest discount, then nearest.
            var best = items
                .Where(item => coveringById.ContainsKey(item.WarehouseId))
                .Select(item =>
                {
                    var entry = coveringById[item.WarehouseId];
                    var discount = entry.Pricing?.CashDiscountPercentage ?? 0;
                    var netPrice = item.ListPrice * (1 - discount / 100m);
                    return (Item: item, Entry: entry, Discount: discount, NetPrice: netPrice);
                })
                .OrderBy(candidate => candidate.NetPrice)
                .ThenByDescending(candidate => candidate.Discount)
                .ThenBy(candidate => candidate.Entry.DistanceKm)
                .FirstOrDefault();

            if (best.Item is null)
            {
                results.Add(new ConfirmShortageLineResultDto
                {
                    Barcode = barcode,
                    Quantity = line.Quantity,
                    Added = false,
                    Reason = items.Count == 0
                        ? "No active warehouse item has this barcode."
                        : "No covering warehouse offers this item."
                });
                continue;
            }

            var addResult = await _cartService.AddItemAsync(
                new AddCartItemDto { WarehouseItemId = best.Item.Id, Quantity = line.Quantity },
                branchId, cancellationToken);
            results.Add(addResult.Succeeded
                ? new ConfirmShortageLineResultDto
                {
                    Barcode = barcode,
                    Quantity = line.Quantity,
                    Added = true,
                    WarehouseItemId = best.Item.Id,
                    WarehouseId = best.Item.WarehouseId,
                    WarehouseName = best.Entry.Warehouse.Name,
                    NetUnitPrice = Math.Round(best.NetPrice, 2)
                }
                : new ConfirmShortageLineResultDto
                {
                    Barcode = barcode,
                    Quantity = line.Quantity,
                    Added = false,
                    Reason = addResult.Message
                });
        }

        return ServiceResult<ConfirmShortageImportResultDto>.Success(new ConfirmShortageImportResultDto
        {
            AddedLines = results.Count(result => result.Added),
            NotAddedLines = results.Count(result => !result.Added),
            Lines = results
        }, "Shortage lines confirmed into the cart.");
    }

    // Same barcode, or same normalized name without barcode, on
    // several rows becomes one line with summed quantity.
    private static List<(RawLine Line, int MergedRows)> MergeDuplicates(List<RawLine> rawLines)
    {
        var merged = new List<(RawLine, int)>();
        var indexByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in rawLines)
        {
            var key = !string.IsNullOrWhiteSpace(raw.Barcode)
                ? "b:" + raw.Barcode.Trim()
                : !string.IsNullOrWhiteSpace(raw.Name)
                    ? "n:" + ActiveIngredient.Normalize(raw.Name)
                    : null;
            if (key is null || !indexByKey.TryGetValue(key, out var index)
                || !TryParseQuantity(raw.QuantityText, out var quantity, out _)
                || !TryParseQuantity(merged[index].Item1.QuantityText, out var existingQuantity, out _))
            {
                if (key is not null && !indexByKey.ContainsKey(key))
                    indexByKey[key] = merged.Count;
                merged.Add((raw, 0));
                continue;
            }

            var (existing, mergedRows) = merged[index];
            merged[index] = (existing with { QuantityText = (existingQuantity + quantity).ToString(CultureInfo.InvariantCulture) }, mergedRows + 1);
        }
        return merged;
    }

    private async Task<ShortageImportLineDto> BuildLineAsync((RawLine Line, int MergedRows) merged, CancellationToken cancellationToken)
    {
        var raw = merged.Line;
        if (!TryParseQuantity(raw.QuantityText, out var quantity, out var quantityDefaulted))
            return ErrorLine(raw, "Quantity must be a positive whole number.");

        if (string.IsNullOrWhiteSpace(raw.Name) && string.IsNullOrWhiteSpace(raw.Barcode))
            return ErrorLine(raw, "Line has neither a name nor a barcode.");

        var candidates = await MatchAsync(raw, cancellationToken);
        return new ShortageImportLineDto
        {
            RowNumber = raw.RowNumber,
            RawName = string.IsNullOrWhiteSpace(raw.Name) ? null : raw.Name.Trim(),
            RawBarcode = string.IsNullOrWhiteSpace(raw.Barcode) ? null : raw.Barcode.Trim(),
            Quantity = quantity,
            QuantityDefaulted = quantityDefaulted,
            MergedDuplicateRows = merged.MergedRows,
            Candidates = candidates
        };
    }

    private static bool TryParseQuantity(string? text, out int quantity, out bool defaulted)
    {
        quantity = 1;
        defaulted = string.IsNullOrWhiteSpace(text);
        if (defaulted)
            return true;
        if (!decimal.TryParse(text!.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            || parsed <= 0 || parsed != decimal.Truncate(parsed) || parsed > int.MaxValue)
            return false;
        quantity = (int)parsed;
        return true;
    }

    private static ShortageImportLineDto ErrorLine(RawLine raw, string error) =>
        new()
        {
            RowNumber = raw.RowNumber,
            RawName = string.IsNullOrWhiteSpace(raw.Name) ? null : raw.Name.Trim(),
            RawBarcode = string.IsNullOrWhiteSpace(raw.Barcode) ? null : raw.Barcode.Trim(),
            Quantity = 0,
            Error = error,
            Candidates = []
        };

    // Matching queries the catalogue per line instead of loading
    // it: exact barcode by index, name candidates by normalized
    // contains.
    private async Task<IReadOnlyList<ShortageMatchCandidateDto>> MatchAsync(RawLine raw, CancellationToken cancellationToken)
    {
        var byBarcode = new Dictionary<string, ShortageMatchCandidateDto>(StringComparer.OrdinalIgnoreCase);

        void Consider(string? barcode, string nameAr, string? nameEn, double confidence)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                return;
            var key = barcode.Trim();
            if (!byBarcode.TryGetValue(key, out var existing) || confidence > existing.Confidence)
            {
                byBarcode[key] = new ShortageMatchCandidateDto
                {
                    Barcode = key,
                    NameAr = nameAr,
                    NameEn = nameEn,
                    Confidence = confidence
                };
            }
        }

        if (!string.IsNullOrWhiteSpace(raw.Barcode))
        {
            var barcode = raw.Barcode.Trim();
            var drugs = await _drugRepository.ToListAsync(
                _drugRepository.Query().Where(drug => drug.IsActive && drug.Barcode == barcode), cancellationToken);
            foreach (var drug in drugs)
                Consider(drug.Barcode, drug.NameAr, drug.NameEn, BarcodeConfidence);
            var items = await _itemRepository.ToListAsync(
                _itemRepository.Query().Where(item => item.Status == WarehouseItemStatus.Active && item.Barcode == barcode), cancellationToken);
            foreach (var item in items)
                Consider(item.Barcode, item.NameAr, item.NameEn, BarcodeConfidence);
            if (byBarcode.Count > 0)
                return TopCandidates(byBarcode);
        }

        if (!string.IsNullOrWhiteSpace(raw.Name))
        {
            var normalized = ActiveIngredient.Normalize(raw.Name);
            if (normalized.Length > 0)
            {
                var drugs = await _drugRepository.ToListAsync(
                    _drugRepository.Query().Where(drug => drug.IsActive
                        && (drug.NormalizedNameAr.Contains(normalized) || drug.NormalizedNameEn.Contains(normalized))),
                    cancellationToken);
                foreach (var drug in drugs)
                    Consider(drug.Barcode, drug.NameAr, drug.NameEn,
                        NameConfidence(normalized, drug.NormalizedNameAr, drug.NormalizedNameEn));

                var items = await _itemRepository.ToListAsync(
                    _itemRepository.Query().Where(item => item.Status == WarehouseItemStatus.Active
                        && (item.NormalizedNameAr.Contains(normalized) || item.NormalizedNameEn.Contains(normalized))),
                    cancellationToken);
                foreach (var item in items)
                    Consider(item.Barcode, item.NameAr, item.NameEn,
                        NameConfidence(normalized, item.NormalizedNameAr, item.NormalizedNameEn));
            }
        }

        return TopCandidates(byBarcode);
    }

    private static IReadOnlyList<ShortageMatchCandidateDto> TopCandidates(Dictionary<string, ShortageMatchCandidateDto> byBarcode) =>
        byBarcode.Values
            .OrderByDescending(candidate => candidate.Confidence)
            .ThenBy(candidate => candidate.NameAr)
            .Take(MaxCandidates)
            .ToList();

    private static double NameConfidence(string normalized, string normalizedAr, string normalizedEn) =>
        normalizedAr == normalized || normalizedEn == normalized
            ? ExactNameConfidence
            : ContainsNameConfidence;

    private static List<RawLine> ReadXlsx(Stream stream)
    {
        // .xlsx is a zip; reject renamed files before parsing.
        Span<byte> signature = stackalloc byte[2];
        if (!stream.CanSeek || stream.Read(signature) != 2 || signature[0] != (byte)'P' || signature[1] != (byte)'K')
            throw new InvalidDataException("File is not an xlsx workbook.");
        stream.Position = 0;

        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.First();
        var rows = new List<string?[]>();
        foreach (var row in sheet.RowsUsed())
        {
            var lastColumn = Math.Max(row.LastCellUsed()?.Address.ColumnNumber ?? 0, 3);
            var cells = new string?[lastColumn];
            for (var column = 1; column <= lastColumn; column++)
                cells[column - 1] = CellText(row.Cell(column));
            rows.Add(cells);
        }
        return ToRawLines(rows);
    }

    // Numeric cells, barcodes especially, must not come back in
    // scientific notation or with a trailing .0.
    private static string? CellText(IXLCell cell)
    {
        if (cell.IsEmpty())
            return null;
        if (cell.DataType == XLDataType.Number)
            return cell.GetDouble().ToString("0.################", CultureInfo.InvariantCulture);
        var text = cell.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static async Task<List<RawLine>> ReadCsvAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream);
        var rows = new List<string?[]>();
        char? delimiter = null;
        while (await reader.ReadLineAsync(cancellationToken) is string line)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            delimiter ??= line.Contains(';') && !line.Contains(',') ? ';' : ',';
            rows.Add(ParseCsvLine(line, delimiter.Value).Select(cell => (string?)cell).ToArray());
        }
        return ToRawLines(rows);
    }

    // Quoted cells may contain the delimiter and escaped quotes.
    private static List<string> ParseCsvLine(string line, char delimiter)
    {
        var cells = new List<string>();
        var current = new System.Text.StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];
            if (inQuotes)
            {
                if (character == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else if (character == '"')
                {
                    inQuotes = false;
                }
                else
                {
                    current.Append(character);
                }
            }
            else if (character == '"')
            {
                inQuotes = true;
            }
            else if (character == delimiter)
            {
                cells.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(character);
            }
        }
        cells.Add(current.ToString().Trim());
        return cells;
    }

    private static List<RawLine> ToRawLines(List<string?[]> rows)
    {
        if (rows.Count == 0)
            return [];

        var nameIndex = 0;
        var quantityIndex = 1;
        var barcodeIndex = 2;
        var startRow = 0;

        var header = rows[0].Select(cell => ActiveIngredient.Normalize(cell)).ToList();
        var foundName = header.FindIndex(cell => NameHeaders.Any(h => ActiveIngredient.Normalize(h) == cell));
        var foundQuantity = header.FindIndex(cell => QuantityHeaders.Any(h => ActiveIngredient.Normalize(h) == cell));
        var foundBarcode = header.FindIndex(cell => BarcodeHeaders.Any(h => ActiveIngredient.Normalize(h) == cell));
        if (foundName >= 0 || foundQuantity >= 0 || foundBarcode >= 0)
        {
            nameIndex = foundName;
            quantityIndex = foundQuantity;
            barcodeIndex = foundBarcode;
            startRow = 1;
        }

        string? Cell(string?[] row, int index) =>
            index >= 0 && index < row.Length && !string.IsNullOrWhiteSpace(row[index]) ? row[index] : null;

        var lines = new List<RawLine>();
        for (var i = startRow; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row.All(cell => string.IsNullOrWhiteSpace(cell)))
                continue;
            lines.Add(new RawLine(i + 1, Cell(row, nameIndex), Cell(row, barcodeIndex), Cell(row, quantityIndex)));
        }
        return lines;
    }
}
