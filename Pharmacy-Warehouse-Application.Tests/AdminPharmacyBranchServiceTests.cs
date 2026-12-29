using Moq;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Tests;

public sealed class AdminPharmacyBranchServiceTests
{
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<ICancellableRepository<Admin>> _adminRepository = new();
    private readonly Mock<ICancellableRepository<Pharmacy>> _pharmacyRepository = new();
    private readonly Mock<ICancellableRepository<PharmacyBranch>> _branchRepository = new();
    private readonly Mock<ICancellableRepository<AdminAuditLog>> _auditLogs = new();
    private readonly Mock<INotificationRepository> _notifications = new();
    private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
    private readonly List<AdminAuditLog> _addedAuditLogs = [];
    private readonly List<Notification> _addedNotifications = [];

    [Fact]
    public async Task GetBranchesAsync_WithoutStatus_ReturnsPendingBranchesWithParentName()
    {
        var admin = CreateAdmin(AdminRole.OperationsAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var pendingBranch = CreateBranch(pharmacy.Id, "Pending branch");
        var approvedBranch = CreateBranch(pharmacy.Id, "Approved branch");
        approvedBranch.Approve(admin.Id);
        var sut = CreateSut(admin, pharmacy, [pendingBranch, approvedBranch]);

        var result = await sut.GetBranchesAsync(new AccountListQuery());

        Assert.True(result.Succeeded);
        Assert.Equal(1, result.Data!.TotalCount);
        var item = Assert.Single(result.Data.Items);
        Assert.Equal(pendingBranch.Id, item.Id);
        Assert.Equal(pharmacy.Name, item.ParentPharmacyName);
        Assert.Equal(ApprovalState.Pending, item.ApprovalStatus);
    }

    [Fact]
    public async Task GetBranchDetailsAsync_WhenBranchExists_ReturnsBranchAndParentName()
    {
        var admin = CreateAdmin(AdminRole.SupportAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        var sut = CreateSut(admin, pharmacy, [branch]);

        var result = await sut.GetBranchDetailsAsync(branch.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(branch.Id, result.Data!.Id);
        Assert.Equal(pharmacy.Name, result.Data.ParentPharmacyName);
        Assert.Equal(branch.Name, result.Data.Name);
    }

    [Fact]
    public async Task ApproveBranchAsync_WhenSuperAdminAndParentCanOperate_ApprovesAuditsAndNotifiesParent()
    {
        var admin = CreateAdmin(AdminRole.SuperAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        var sut = CreateSut(admin, pharmacy, [branch]);

        var result = await sut.ApproveBranchAsync(branch.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(ApprovalState.Approved, result.Data!.ApprovalStatus);
        Assert.True(result.Data.IsActive);
        Assert.Equal(admin.Id, result.Data.ReviewedByAdminId);
        var auditLog = Assert.Single(_addedAuditLogs);
        Assert.Equal("PharmacyBranchApproved", auditLog.Action);
        Assert.Equal("PharmacyBranch", auditLog.EntityType);
        Assert.Equal(branch.Id, auditLog.EntityId);
        Assert.Equal(2, _addedNotifications.Count);
        Assert.Contains(_addedNotifications, notification => notification.Type == NotificationType.WhatsApp && notification.UserId == pharmacy.Id);
        Assert.Contains(_addedNotifications, notification => notification.Type == NotificationType.InApp && notification.UserId == pharmacy.Id);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ApproveBranchAsync_WhenAdminIsNotSuperAdmin_Returns403AndDoesNotSave()
    {
        var admin = CreateAdmin(AdminRole.OperationsAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        var sut = CreateSut(admin, pharmacy, [branch]);

        var result = await sut.ApproveBranchAsync(branch.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(403, result.StatusCode);
        Assert.Equal(ApprovalState.Pending, branch.ApprovalStatus);
        Assert.Empty(_addedAuditLogs);
        Assert.Empty(_addedNotifications);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ApproveBranchAsync_WhenBranchIsNotPending_Returns409()
    {
        var admin = CreateAdmin(AdminRole.SuperAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        branch.Approve(admin.Id);
        var sut = CreateSut(admin, pharmacy, [branch]);

        var result = await sut.ApproveBranchAsync(branch.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ApproveBranchAsync_WhenParentCannotOperate_Returns409AndKeepsBranchPending()
    {
        var admin = CreateAdmin(AdminRole.SuperAdmin);
        var pharmacy = CreatePharmacy(approved: false);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        var sut = CreateSut(admin, pharmacy, [branch]);

        var result = await sut.ApproveBranchAsync(branch.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(409, result.StatusCode);
        Assert.Equal(ApprovalState.Pending, branch.ApprovalStatus);
        Assert.False(branch.IsActive);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RejectBranchAsync_WhenSuperAdminProvidesReason_RejectsAuditsAndNotifiesParent()
    {
        var admin = CreateAdmin(AdminRole.SuperAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        var sut = CreateSut(admin, pharmacy, [branch]);

        var result = await sut.RejectBranchAsync(branch.Id, new ReasonRequestDto { Reason = "  License photo is unclear.  " });

        Assert.True(result.Succeeded);
        Assert.Equal(ApprovalState.Rejected, result.Data!.ApprovalStatus);
        Assert.False(result.Data.IsActive);
        Assert.Equal("License photo is unclear.", result.Data.RejectionReason);
        var auditLog = Assert.Single(_addedAuditLogs);
        Assert.Equal("PharmacyBranchRejected", auditLog.Action);
        Assert.Equal("License photo is unclear.", auditLog.Reason);
        Assert.Equal(2, _addedNotifications.Count);
        Assert.All(_addedNotifications, notification => Assert.Contains("License photo is unclear.", notification.Message));
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RejectBranchAsync_WithoutReason_Returns400AndDoesNotSave()
    {
        var admin = CreateAdmin(AdminRole.SuperAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var branch = CreateBranch(pharmacy.Id, "Branch");
        var sut = CreateSut(admin, pharmacy, [branch]);

        var result = await sut.RejectBranchAsync(branch.Id, new ReasonRequestDto { Reason = "   " });

        Assert.False(result.Succeeded);
        Assert.Equal(400, result.StatusCode);
        Assert.Equal(ApprovalState.Pending, branch.ApprovalStatus);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetBranchDetailsAsync_WhenBranchDoesNotExist_Returns404()
    {
        var admin = CreateAdmin(AdminRole.OperationsAdmin);
        var pharmacy = CreatePharmacy(approved: true);
        var sut = CreateSut(admin, pharmacy, []);

        var result = await sut.GetBranchDetailsAsync(Guid.NewGuid());

        Assert.False(result.Succeeded);
        Assert.Equal(404, result.StatusCode);
    }

    private AdminPharmacyBranchService CreateSut(Admin admin, Pharmacy pharmacy, List<PharmacyBranch> branches)
    {
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.UserId).Returns(admin.Id);
        _currentUser.SetupGet(x => x.IpAddress).Returns("127.0.0.1");
        _adminRepository.Setup(x => x.GetByIdAsync(admin.Id, It.IsAny<CancellationToken>())).ReturnsAsync(admin);
        _pharmacyRepository.Setup(x => x.GetByIdAsync(pharmacy.Id, It.IsAny<CancellationToken>())).ReturnsAsync(pharmacy);
        _pharmacyRepository.Setup(x => x.Query()).Returns(() => new[] { pharmacy }.AsQueryable());
        _pharmacyRepository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<Pharmacy>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<Pharmacy> query, CancellationToken _) => query.ToList());
        _branchRepository.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, CancellationToken _) => branches.FirstOrDefault(branch => branch.Id == id));
        _branchRepository.Setup(x => x.Query()).Returns(() => branches.AsQueryable());
        _branchRepository.Setup(x => x.CountAsync(It.IsAny<IQueryable<PharmacyBranch>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<PharmacyBranch> query, CancellationToken _) => query.Count());
        _branchRepository.Setup(x => x.ToListAsync(It.IsAny<IQueryable<PharmacyBranch>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IQueryable<PharmacyBranch> query, CancellationToken _) => query.ToList());
        _auditLogs.Setup(x => x.AddAsync(It.IsAny<AdminAuditLog>(), It.IsAny<CancellationToken>()))
            .Callback<AdminAuditLog, CancellationToken>((auditLog, _) => _addedAuditLogs.Add(auditLog))
            .Returns(Task.CompletedTask);
        _notifications.Setup(x => x.AddNotificationAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .Callback<Notification, CancellationToken>((notification, _) => _addedNotifications.Add(notification))
            .Returns(Task.CompletedTask);
        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return new AdminPharmacyBranchService(_currentUser.Object, _adminRepository.Object, _pharmacyRepository.Object,
            _branchRepository.Object, _auditLogs.Object, _notifications.Object, _unitOfWork.Object);
    }

    private static Admin CreateAdmin(AdminRole role)
    {
        var admin = new Admin("admin@example.com", "01000000000", "Platform", "Admin", role)
        {
            Id = Guid.NewGuid()
        };
        admin.Approve(Guid.NewGuid());
        return admin;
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
}
