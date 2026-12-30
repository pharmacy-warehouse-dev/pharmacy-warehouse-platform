using System.Linq.Expressions;
using System.Text;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class ShortageImportTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly List<Drug> _drugs = [];
    private readonly List<WarehouseItem> _items = [];

    [Fact]
    public async Task ImportExcelAsync_CsvWithHeaders_MatchesBarcodeAndName()
    {
        SeedDrug();
        var csv = "name,quantity,barcode\nPanadol Extra,10,6221000000001\nAugmentin,5,\nUnknown Drug,2,\n";
        var sut = CreateSut();

        var result = await ImportCsvAsync(sut, csv);

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.Data!.TotalLines);
        Assert.Equal(1.0, result.Data.Lines[0].Candidates[0].Confidence);
        Assert.Equal(10, result.Data.Lines[0].Quantity);
        Assert.Empty(result.Data.Lines[1].Candidates);
        Assert.Equal(2, result.Data.UnmatchedLines);
    }

    [Fact]
    public async Task ImportExcelAsync_ArabicHeadersAndMissingQuantity_DefaultsQuantity()
    {
        SeedDrug();
        var csv = "الصنف,الكمية\nPanadol Extra,\n";
        var sut = CreateSut();

        var result = await ImportCsvAsync(sut, csv);

        Assert.True(result.Succeeded);
        var line = Assert.Single(result.Data!.Lines);
        Assert.Equal(1, line.Quantity);
        Assert.True(line.QuantityDefaulted);
        Assert.NotEmpty(line.Candidates);
    }

    [Fact]
    public async Task ImportExcelAsync_BadQuantityRow_ReturnsErrorLine()
    {
        var csv = "name,quantity\nPanadol Extra,abc\n";
        var sut = CreateSut();

        var result = await ImportCsvAsync(sut, csv);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Data!.ErrorLines);
        Assert.NotNull(result.Data.Lines[0].Error);
    }

    [Fact]
    public async Task ImportExcelAsync_Xlsx_ReadsFirstSheet()
    {
        SeedDrug();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Shortage");
        sheet.Cell(1, 1).Value = "name";
        sheet.Cell(1, 2).Value = "quantity";
        sheet.Cell(2, 1).Value = "Panadol Extra";
        sheet.Cell(2, 2).Value = 7;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        var sut = CreateSut();

        var result = await sut.ImportExcelAsync(stream, "shortage.xlsx", stream.Length);

        Assert.True(result.Succeeded);
        var line = Assert.Single(result.Data!.Lines);
        Assert.Equal(7, line.Quantity);
        Assert.Equal("6221000000001", line.Candidates[0].Barcode);
    }

    [Fact]
    public async Task ImportExcelAsync_WrongExtension_Returns400()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("x"));
        var sut = CreateSut();

        var result = await sut.ImportExcelAsync(stream, "shortage.pdf", stream.Length);

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
    }


    [Fact]
    public async Task ImportExcelAsync_QuotedCsvAndDuplicates_MergesRows()
    {
        SeedDrug();
        var csv = "name,quantity,barcode\n\"Panadol, Extra\",10,6221000000001\nPanadol Extra,5,6221000000001\n";
        var sut = CreateSut();

        var result = await ImportCsvAsync(sut, csv);

        Assert.True(result.Succeeded);
        var line = Assert.Single(result.Data!.Lines);
        Assert.Equal(15, line.Quantity);
        Assert.Equal(1, line.MergedDuplicateRows);
    }

    [Fact]
    public async Task ImportExcelAsync_FractionalQuantity_ReturnsErrorLine()
    {
        var csv = "name,quantity\nPanadol Extra,2.5\n";
        var sut = CreateSut();

        var result = await ImportCsvAsync(sut, csv);

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Data!.ErrorLines);
    }

    private void SeedDrug()
    {
        var drug = Drug.Create("بانادول اكسترا", "Panadol Extra", "6221000000001");
        _drugs.Add(drug);
    }

    private static async Task<Pharmacy_Warehouse_Application.Common.ServiceResult<Pharmacy_Warehouse_Application.DTO.Pharmacy.Shortage.ShortageImportResultDto>> ImportCsvAsync(ShortageImportService sut, string content)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));
        return await sut.ImportExcelAsync(stream, "shortage.csv", stream.Length);
    }

    private ShortageImportService CreateSut()
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy", "01000000001", "01000000002",
            "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", 30.05, 31.25)
        {
            Id = Guid.NewGuid()
        };
        pharmacy.Approve(Guid.NewGuid());
        _pharmacyAccess.Setup(x => x.GetCurrentAsync(true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ServiceResult<PharmacyAccessContext>.Success(
                new PharmacyAccessContext(pharmacy.Id, MemberRole.PharmacyAdmin, pharmacy), "Pharmacy access resolved."));

        return new ShortageImportService(_pharmacyAccess.Object,
            CreateRepository(_drugs, drug => drug.Id), CreateRepository(_items, item => item.Id),
            CreateRepository(new List<PharmacyBranch>(), branch => branch.Id),
            Mock.Of<ICoveringWarehouseService>(), Mock.Of<IPharmacyCartService>(),
            NullLogger<ShortageImportService>.Instance);
    }

    private static ICancellableRepository<T> CreateRepository<T>(List<T> items, Func<T, Guid> id) where T : class
    {
        var repository = new Mock<ICancellableRepository<T>>();
        repository.Setup(x => x.Query()).Returns(() => items.AsQueryable());
        repository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<T>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<T> query, CancellationToken _) => (IReadOnlyList<T>)query.ToList());
        repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<T, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<T, bool>> predicate, CancellationToken _) => items.FirstOrDefault(predicate.Compile()));
        repository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid entityId, CancellationToken _) => items.FirstOrDefault(item => id(item) == entityId));
        repository.Setup(x => x.AddAsync(It.IsAny<T>(), It.IsAny<CancellationToken>()))
            .Callback<T, CancellationToken>((item, _) => items.Add(item))
            .Returns(Task.CompletedTask);
        repository.Setup(x => x.Delete(It.IsAny<T>()))
            .Callback<T>(item => items.Remove(item));
        return repository.Object;
    }
}

