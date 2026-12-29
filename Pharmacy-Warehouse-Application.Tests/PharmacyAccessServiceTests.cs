using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacyAccessServiceTests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICancellableRepository<Pharmacy>> _pharmacyRepository = new();
    private readonly Mock<ICancellableRepository<PharmacyEmployee>> _employeeRepository = new();
    private readonly Mock<ICancellableRepository<PharmacyBranch>> _branchRepository = new();

    [Fact]
    public async Task GetCurrentAsync_WhenPharmacyAdmin_ReturnsParentPharmacyContext()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var sut = CreateSut(pharmacy, [], []);
        SetupCurrentUser(pharmacy.Id, MemberRole.PharmacyAdmin);

        var result = await sut.GetCurrentAsync(requireOperating: true);

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsPharmacyAdmin);
        Assert.Equal(pharmacy.Id, result.Data.Pharmacy.Id);
        Assert.Null(result.Data.Branch);
    }

    [Fact]
    public async Task GetCurrentAsync_WhenBranchEmployee_ReturnsParentAndOwnBranchContext()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var employee = CreateEmployee(pharmacy.Id, branch.Id);
        var sut = CreateSut(pharmacy, [branch], [employee]);
        SetupCurrentUser(employee.Id, MemberRole.BranchEmployee, pharmacy.Id, branch.Id);

        var result = await sut.GetCurrentAsync(requireOperating: true);

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.IsBranchEmployee);
        Assert.Equal(pharmacy.Id, result.Data.Pharmacy.Id);
        Assert.Equal(branch.Id, result.Data.Branch!.Id);
    }

    [Fact]
    public async Task GetCurrentPharmacyAdminAsync_WhenBranchEmployee_Returns403()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var employee = CreateEmployee(pharmacy.Id, branch.Id);
        var sut = CreateSut(pharmacy, [branch], [employee]);
        SetupCurrentUser(employee.Id, MemberRole.BranchEmployee, pharmacy.Id, branch.Id);

        var result = await sut.GetCurrentPharmacyAdminAsync();

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task EnsureBranchAccessAsync_WhenEmployeeRequestsAnotherBranch_Returns404()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var ownBranch = CreateBranch(pharmacy.Id, approved: true);
        var otherBranch = CreateBranch(pharmacy.Id, approved: true);
        var employee = CreateEmployee(pharmacy.Id, ownBranch.Id);
        var sut = CreateSut(pharmacy, [ownBranch, otherBranch], [employee]);
        SetupCurrentUser(employee.Id, MemberRole.BranchEmployee, pharmacy.Id, ownBranch.Id);
        var access = (await sut.GetCurrentAsync(requireOperating: true)).Data!;

        var result = await sut.EnsureBranchAccessAsync(access, otherBranch.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task EnsureBranchAccessAsync_WhenAdminRequestsOwnedBranch_ReturnsBranch()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var sut = CreateSut(pharmacy, [branch], []);
        SetupCurrentUser(pharmacy.Id, MemberRole.PharmacyAdmin);
        var access = (await sut.GetCurrentAsync(requireOperating: true)).Data!;

        var result = await sut.EnsureBranchAccessAsync(access, branch.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(branch.Id, result.Data!.Id);
    }

    [Fact]
    public async Task EnsureBranchAccessAsync_WhenAdminRequestsAnotherPharmacyBranch_Returns404()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var otherBranch = CreateBranch(Guid.NewGuid(), approved: true);
        var sut = CreateSut(pharmacy, [otherBranch], []);
        SetupCurrentUser(pharmacy.Id, MemberRole.PharmacyAdmin);
        var access = (await sut.GetCurrentAsync(requireOperating: true)).Data!;

        var result = await sut.EnsureBranchAccessAsync(access, otherBranch.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task GetCurrentAsync_WhenEmployeeBranchCannotOperateAndOperatingRequired_Returns403()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: false);
        var employee = CreateEmployee(pharmacy.Id, branch.Id);
        var sut = CreateSut(pharmacy, [branch], [employee]);
        SetupCurrentUser(employee.Id, MemberRole.BranchEmployee, pharmacy.Id, branch.Id);

        var result = await sut.GetCurrentAsync(requireOperating: true);

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public async Task GetCurrentAsync_WhenEmployeeClaimsDoNotMatchAccount_Returns401()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var employee = CreateEmployee(pharmacy.Id, branch.Id);
        var sut = CreateSut(pharmacy, [branch], [employee]);
        SetupCurrentUser(employee.Id, MemberRole.BranchEmployee, pharmacy.Id, Guid.NewGuid());

        var result = await sut.GetCurrentAsync(requireOperating: true);

        Assert.False(result.Succeeded);
        Assert.Equal(401, result.StatusCode);
    }

    private PharmacyAccessService CreateSut(Pharmacy pharmacy, List<PharmacyBranch> branches, List<PharmacyEmployee> employees)
    {
        _pharmacyRepository.Setup(x => x.GetByIdAsync(pharmacy.Id, It.IsAny<CancellationToken>())).ReturnsAsync(pharmacy);
        _employeeRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => employees.FirstOrDefault(employee => employee.Id == id));
        _branchRepository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<PharmacyBranch, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<PharmacyBranch, bool>> predicate, CancellationToken _) => branches.FirstOrDefault(predicate.Compile()));

        return new PharmacyAccessService(_currentUser.Object, _pharmacyRepository.Object, _employeeRepository.Object, _branchRepository.Object);
    }

    private void SetupCurrentUser(Guid userId, MemberRole role, Guid? parentPharmacyId = null, Guid? branchId = null)
    {
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.UserId).Returns(userId);
        _currentUser.SetupGet(x => x.MemberRole).Returns(role);
        _currentUser.SetupGet(x => x.ParentPharmacyId).Returns(parentPharmacyId);
        _currentUser.SetupGet(x => x.BranchId).Returns(branchId);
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

    private static PharmacyBranch CreateBranch(Guid parentPharmacyId, bool approved)
    {
        var branch = new PharmacyBranch(parentPharmacyId, "Branch", "01000000001", "01000000002", "01000000003",
            "Cairo", "Nasr City", "Branch Street", "license.png", 30.05, 31.25);

        if (approved)
            branch.Approve(Guid.NewGuid());

        return branch;
    }

    private static PharmacyEmployee CreateEmployee(Guid parentPharmacyId, Guid branchId) =>
        new(parentPharmacyId, branchId, "employee@example.com", "01000000004", "Branch", "Employee")
        {
            Id = Guid.NewGuid()
        };
}
