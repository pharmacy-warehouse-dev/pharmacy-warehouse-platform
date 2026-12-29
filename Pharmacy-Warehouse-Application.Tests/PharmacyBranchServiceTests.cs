using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacyBranchServiceTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<ICancellableRepository<PharmacyBranch>> _branchRepository = new();
    private readonly Mock<ICancellableRepository<PharmacyEmployee>> _employeeRepository = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();

    [Fact]
    public async Task CreateBranchAsync_WhenParentCanOperate_ReturnsPendingBranchAndSaves()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branches = new List<PharmacyBranch>();
        var sut = CreateSut(pharmacy, branches);

        var result = await sut.CreateBranchAsync(CreateProfile());

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        Assert.NotNull(result.Data);
        Assert.Equal(pharmacy.Id, result.Data!.ParentPharmacyId);
        Assert.Equal(ApprovalState.Pending, result.Data.ApprovalStatus);
        Assert.False(result.Data.IsActive);
        Assert.Single(branches);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateBranchAsync_WhenParentCannotOperate_Returns403AndDoesNotSave()
    {
        var pharmacy = CreatePharmacy(approved: false);
        var branches = new List<PharmacyBranch>();
        var sut = CreateSut(pharmacy, branches);

        var result = await sut.CreateBranchAsync(CreateProfile());

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
        Assert.Empty(branches);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetBranchesAsync_ReturnsOnlyCurrentPharmacyBranches()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var ownBranch = CreateBranch(pharmacy.Id, "Own branch");
        var otherBranch = CreateBranch(Guid.NewGuid(), "Other branch");
        var sut = CreateSut(pharmacy, [ownBranch, otherBranch]);

        var result = await sut.GetBranchesAsync();

        Assert.True(result.Succeeded);
        var branch = Assert.Single(result.Data!);
        Assert.Equal(ownBranch.Id, branch.Id);
    }

    [Fact]
    public async Task UpdateBranchAsync_WhenBranchBelongsToAnotherPharmacy_Returns404()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var otherBranch = CreateBranch(Guid.NewGuid(), "Other branch");
        var sut = CreateSut(pharmacy, [otherBranch]);

        var result = await sut.UpdateBranchAsync(otherBranch.Id, CreateProfile());

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateBranchAsync_WhenLocationChangesOnApprovedBranch_ReturnsPendingInactiveBranch()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        branch.Approve(Guid.NewGuid());
        var sut = CreateSut(pharmacy, [branch]);

        var result = await sut.UpdateBranchAsync(branch.Id, CreateProfile(latitude: 31.25, longitude: 30.05));

        Assert.True(result.Succeeded);
        Assert.Equal(ApprovalState.Pending, result.Data!.ApprovalStatus);
        Assert.False(result.Data.IsActive);
        Assert.Null(result.Data.ReviewedByAdminId);
        Assert.Null(result.Data.ReviewedAt);
    }

    [Fact]
    public async Task UpdateBranchAsync_WhenOnlyProfileDataChanges_KeepsApprovedActiveBranch()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        branch.Approve(Guid.NewGuid());
        var sut = CreateSut(pharmacy, [branch]);

        var result = await sut.UpdateBranchAsync(branch.Id, CreateProfile(name: "Updated branch"));

        Assert.True(result.Succeeded);
        Assert.Equal("Updated branch", result.Data!.Name);
        Assert.Equal(ApprovalState.Approved, result.Data.ApprovalStatus);
        Assert.True(result.Data.IsActive);
    }

    [Fact]
    public async Task UpdateBranchAsync_WhenDeactivatedBranchLocationChanges_Returns409AndKeepsBranchDeactivated()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        branch.Approve(Guid.NewGuid());
        branch.Deactivate("Closed for renovation.");
        var sut = CreateSut(pharmacy, [branch]);

        var result = await sut.UpdateBranchAsync(branch.Id, CreateProfile(latitude: 31.25, longitude: 30.05));

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal(ApprovalState.Approved, branch.ApprovalStatus);
        Assert.False(branch.IsActive);
        Assert.Equal("Closed for renovation.", branch.DeactivationReason);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeactivateBranchAsync_WhenBranchIsApprovedAndActive_ReturnsInactiveBranchWithReason()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        branch.Approve(Guid.NewGuid());
        var employee = new PharmacyEmployee(pharmacy.Id, branch.Id, "employee@example.com", "01000000004", "Branch", "Employee")
        {
            Id = Guid.NewGuid()
        };
        var sut = CreateSut(pharmacy, [branch], [employee]);

        var result = await sut.DeactivateBranchAsync(branch.Id, new ReasonRequestDto { Reason = "  Closed for renovation.  " });

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsActive);
        Assert.Equal("Closed for renovation.", result.Data.DeactivationReason);
        Assert.False(employee.IsActiveUser);
        Assert.Equal("Closed for renovation.", employee.DeactivationReason);
        _refreshTokens.Verify(x => x.RevokeAllForUserAsync(employee.Id, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeactivateBranchAsync_WhenBranchIsPending_Returns409()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        var sut = CreateSut(pharmacy, [branch]);

        var result = await sut.DeactivateBranchAsync(branch.Id, new ReasonRequestDto { Reason = "Closed." });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private PharmacyBranchService CreateSut(Pharmacy pharmacy, List<PharmacyBranch> branches, List<PharmacyEmployee>? employees = null)
    {
        employees ??= [];
        var access = new PharmacyAccessContext(pharmacy.Id, MemberRole.PharmacyAdmin, pharmacy);
        _pharmacyAccess.Setup(x => x.GetCurrentPharmacyAdminAsync(It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(pharmacy.CanOperate()
                ? ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved.")
                : ServiceResult<PharmacyAccessContext>.Failure("Your pharmacy must be active and approved to access this resource.", 403));
        _pharmacyAccess.Setup(x => x.EnsureBranchAccessAsync(It.IsAny<PharmacyAccessContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PharmacyAccessContext _, Guid branchId, CancellationToken _) =>
            {
                var branch = branches.FirstOrDefault(candidate => candidate.Id == branchId && candidate.ParentPharmacyId == pharmacy.Id);
                return branch is null
                    ? ServiceResult<PharmacyBranch>.Failure("Pharmacy branch was not found.", 404)
                    : ServiceResult<PharmacyBranch>.Success(branch, "Pharmacy branch access granted.");
            });
        _branchRepository.Setup(x => x.AddAsync(It.IsAny<PharmacyBranch>(), It.IsAny<CancellationToken>()))
            .Callback<PharmacyBranch, CancellationToken>((branch, _) => branches.Add(branch))
            .Returns(Task.CompletedTask);
        _branchRepository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<PharmacyBranch, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<PharmacyBranch, bool>> predicate, CancellationToken _) => branches.FirstOrDefault(predicate.Compile()));
        _branchRepository.Setup(x => x.Query()).Returns(() => branches.AsQueryable());
        _branchRepository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<PharmacyBranch>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<PharmacyBranch> query, CancellationToken _) => query.ToList());
        _employeeRepository.Setup(x => x.Query()).Returns(() => employees.AsQueryable());
        _employeeRepository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<PharmacyEmployee>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<PharmacyEmployee> query, CancellationToken _) => query.ToList());
        _refreshTokens.Setup(x => x.RevokeAllForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new PharmacyBranchService(_pharmacyAccess.Object, _branchRepository.Object,
            _employeeRepository.Object, _refreshTokens.Object, _unitOfWork.Object);
    }

    private static Pharmacy CreatePharmacy(bool approved)
    {
        var pharmacy = new Pharmacy("pharmacy@example.com", "01000000000", "Pharmacy", "Owner", "Main pharmacy", "01000000001", "01000000002",
            "01000000003", "Cairo", "Nasr City", "Main Street", "license.png", 30.05, 31.25)
        {
            Id = Guid.NewGuid()
        };

        if (approved)
            pharmacy.Approve(Guid.NewGuid());

        return pharmacy;
    }

    private static PharmacyBranch CreateBranch(Guid parentPharmacyId, string name) =>
        new(parentPharmacyId, name, "01000000001", "01000000002", "01000000003", "Cairo", "Nasr City", "Branch Street", "license.png", 30.05, 31.25);

    private static PharmacyProfileDto CreateProfile(string name = "Branch", double latitude = 30.05, double longitude = 31.25) =>
        new()
        {
            Name = name,
            OwnerPhone = "01000000001",
            PurchasingManagerPhone = "01000000002",
            WhatsappPhone = "01000000003",
            Governorate = "Cairo",
            DistrictOrMarkaz = "Nasr City",
            Street = "Branch Street",
            LicensePhoto = "license.png",
            Location = new GeoPointDto { Latitude = latitude, Longitude = longitude }
        };
}
