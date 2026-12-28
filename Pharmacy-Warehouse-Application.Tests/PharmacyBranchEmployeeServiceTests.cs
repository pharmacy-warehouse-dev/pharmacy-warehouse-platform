using System.Linq.Expressions;
using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Enums;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class PharmacyBranchEmployeeServiceTests
{
    private readonly Mock<IPharmacyAccessService> _pharmacyAccess = new();
    private readonly Mock<ICancellableRepository<PharmacyEmployee>> _employeeRepository = new();
    private readonly Mock<IIdentityUserService> _identityUsers = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private PharmacyEmployee? _createdEmployee;

    [Fact]
    public async Task CreateEmployeeAsync_WhenBranchCanOperate_CreatesApprovedActiveEmployee()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var sut = CreateSut(pharmacy, [branch], []);

        var result = await sut.CreateEmployeeAsync(branch.Id, CreateRequest());

        Assert.True(result.Succeeded);
        Assert.Equal(201, result.StatusCode);
        Assert.Equal(pharmacy.Id, result.Data!.ParentPharmacyId);
        Assert.Equal(branch.Id, result.Data.BranchId);
        Assert.Equal(ApprovalState.Approved, result.Data.ApprovalStatus);
        Assert.True(result.Data.IsActiveUser);
        Assert.NotNull(_createdEmployee);
        Assert.Equal(UserType.Pharmacy, _createdEmployee!.AccountType);
        _identityUsers.Verify(x => x.CreateAsync(It.IsAny<User>(), "Password123"), Times.Once);
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenBranchBelongsToAnotherPharmacy_Returns404()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var otherBranch = CreateBranch(Guid.NewGuid(), approved: true);
        var sut = CreateSut(pharmacy, [otherBranch], []);

        var result = await sut.CreateEmployeeAsync(otherBranch.Id, CreateRequest());

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
        _identityUsers.Verify(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenBranchIsPending_Returns409()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: false);
        var sut = CreateSut(pharmacy, [branch], []);

        var result = await sut.CreateEmployeeAsync(branch.Id, CreateRequest());

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        _identityUsers.Verify(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenEmailIsDuplicate_Returns409()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var sut = CreateSut(pharmacy, [branch], []);
        _identityUsers.Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<string>()))
            .ReturnsAsync(UserCreationResult.Failed(IdentityUserOperationFailure.DuplicateEmail,
                new Dictionary<string, string[]> { ["email"] = ["Email is already in use."] }));

        var result = await sut.CreateEmployeeAsync(branch.Id, CreateRequest());

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Contains("email", result.Errors.Keys);
    }

    [Fact]
    public async Task CreateEmployeeAsync_WhenPasswordsDoNotMatch_Returns400()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var sut = CreateSut(pharmacy, [branch], []);
        var request = CreateRequest(confirmPassword: "Different123");

        var result = await sut.CreateEmployeeAsync(branch.Id, request);

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        _identityUsers.Verify(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task GetEmployeesAsync_ReturnsOnlyEmployeesForOwnedBranch()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var otherBranch = CreateBranch(pharmacy.Id, approved: true);
        var ownEmployee = CreateEmployee(pharmacy.Id, branch.Id, "own@example.com", "01000000004");
        var otherEmployee = CreateEmployee(pharmacy.Id, otherBranch.Id, "other@example.com", "01000000005");
        var sut = CreateSut(pharmacy, [branch, otherBranch], [ownEmployee, otherEmployee]);

        var result = await sut.GetEmployeesAsync(branch.Id);

        Assert.True(result.Succeeded);
        var employee = Assert.Single(result.Data!);
        Assert.Equal(ownEmployee.Id, employee.Id);
    }

    [Fact]
    public async Task DeactivateEmployeeAsync_WhenEmployeeBelongsToPharmacy_DeactivatesAndRevokesTokens()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var employee = CreateEmployee(pharmacy.Id, branch.Id, "employee@example.com", "01000000004");
        var sut = CreateSut(pharmacy, [branch], [employee]);

        var result = await sut.DeactivateEmployeeAsync(employee.Id, new ReasonRequestDto { Reason = "  Left the branch.  " });

        Assert.True(result.Succeeded);
        Assert.False(result.Data!.IsActiveUser);
        Assert.Equal("Left the branch.", result.Data.DeactivationReason);
        _refreshTokens.Verify(x => x.RevokeAllForUserAsync(employee.Id, It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeactivateEmployeeAsync_WhenEmployeeBelongsToAnotherPharmacy_Returns404()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var otherEmployee = CreateEmployee(Guid.NewGuid(), Guid.NewGuid(), "other@example.com", "01000000004");
        var sut = CreateSut(pharmacy, [branch], [otherEmployee]);

        var result = await sut.DeactivateEmployeeAsync(otherEmployee.Id, new ReasonRequestDto { Reason = "Left." });

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
        Assert.True(otherEmployee.IsActiveUser);
        _refreshTokens.Verify(x => x.RevokeAllForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeactivateEmployeeAsync_WhenAlreadyInactive_Returns409()
    {
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, approved: true);
        var employee = CreateEmployee(pharmacy.Id, branch.Id, "employee@example.com", "01000000004");
        employee.Deactivate("Left.");
        var sut = CreateSut(pharmacy, [branch], [employee]);

        var result = await sut.DeactivateEmployeeAsync(employee.Id, new ReasonRequestDto { Reason = "Left again." });

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private PharmacyBranchEmployeeService CreateSut(Pharmacy pharmacy, List<PharmacyBranch> branches, List<PharmacyEmployee> employees)
    {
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
        _employeeRepository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<Expression<Func<PharmacyEmployee, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Expression<Func<PharmacyEmployee, bool>> predicate, CancellationToken _) => employees.FirstOrDefault(predicate.Compile()));
        _employeeRepository.Setup(x => x.Query()).Returns(() => employees.AsQueryable());
        _employeeRepository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<PharmacyEmployee>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<PharmacyEmployee> query, CancellationToken _) => query.ToList());
        _identityUsers.Setup(x => x.CreateAsync(It.IsAny<User>(), It.IsAny<string>()))
            .Callback<User, string>((user, _) => _createdEmployee = (PharmacyEmployee)user)
            .ReturnsAsync(UserCreationResult.Success());
        _refreshTokens.Setup(x => x.RevokeAllForUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new PharmacyBranchEmployeeService(_pharmacyAccess.Object, _employeeRepository.Object,
            _identityUsers.Object, _refreshTokens.Object, _unitOfWork.Object);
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

    private static PharmacyEmployee CreateEmployee(Guid parentPharmacyId, Guid branchId, string email, string phoneNumber) =>
        new(parentPharmacyId, branchId, email, phoneNumber, "Branch", "Employee")
        {
            Id = Guid.NewGuid()
        };

    private static UserRequestDto CreateRequest(string confirmPassword = "Password123") =>
        new()
        {
            Email = "employee@example.com",
            PhoneNumber = "01000000004",
            FirstName = "Branch",
            LastName = "Employee",
            Password = "Password123",
            ConfirmPassword = confirmPassword
        };
}
