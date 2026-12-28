using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Admin;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class AdminPharmacyBranchService : IAdminPharmacyBranchService
{
    private readonly ICurrentUserService _currentUser;
    private readonly ICancellableRepository<Admin> _adminRepository;
    private readonly ICancellableRepository<Pharmacy> _pharmacyRepository;
    private readonly ICancellableRepository<PharmacyBranch> _branchRepository;
    private readonly ICancellableRepository<AdminAuditLog> _auditLogs;
    private readonly INotificationRepository _notifications;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public AdminPharmacyBranchService(ICurrentUserService currentUser, ICancellableRepository<Admin> adminRepository,
        ICancellableRepository<Pharmacy> pharmacyRepository, ICancellableRepository<PharmacyBranch> branchRepository,
        ICancellableRepository<AdminAuditLog> auditLogs, INotificationRepository notifications, ICancellableUnitOfWork unitOfWork)
    {
        _currentUser = currentUser;
        _adminRepository = adminRepository;
        _pharmacyRepository = pharmacyRepository;
        _branchRepository = branchRepository;
        _auditLogs = auditLogs;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<PagedResponse<AdminPharmacyBranchListItemDto>>> GetBranchesAsync(AccountListQuery query, CancellationToken cancellationToken = default)
    {
        if (query is null)
            return ServiceResult<PagedResponse<AdminPharmacyBranchListItemDto>>.Failure("Query parameters are required.", StatusCodes.Status400BadRequest);

        var validationErrors = ValidateAccountListQuery(query);
        if (validationErrors.Count > 0)
            return ServiceResult<PagedResponse<AdminPharmacyBranchListItemDto>>.Failure("Validation failed.", StatusCodes.Status400BadRequest, validationErrors);

        var status = query.Status ?? ApprovalState.Pending;
        var branchesQuery = _branchRepository.Query().Where(branch => branch.ApprovalStatus == status);

        if (!string.IsNullOrWhiteSpace(query.Governorate))
        {
            var governorate = query.Governorate.Trim().ToLower();
            branchesQuery = branchesQuery.Where(branch => branch.Governorate.ToLower() == governorate);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            branchesQuery = branchesQuery.Where(branch =>
                branch.Name.ToLower().Contains(search)
                || branch.OwnerPhone.ToLower().Contains(search)
                || branch.PurchasingManagerPhone.ToLower().Contains(search)
                || branch.WhatsappPhone.ToLower().Contains(search));
        }

        var totalCount = await _branchRepository.CountAsync(branchesQuery, cancellationToken);
        var skip = (int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue);
        var pageQuery = branchesQuery
            .OrderByDescending(branch => branch.CreatedAt)
            .ThenByDescending(branch => branch.Id)
            .Skip(skip)
            .Take(query.PageSize);
        var branches = await _branchRepository.ToListAsync(pageQuery, cancellationToken);
        var parentPharmacyIds = branches.Select(branch => branch.ParentPharmacyId).Distinct().ToList();
        var parentPharmacies = parentPharmacyIds.Count == 0
            ? []
            : await _pharmacyRepository.ToListAsync(_pharmacyRepository.Query().Where(pharmacy => parentPharmacyIds.Contains(pharmacy.Id)), cancellationToken);
        var parentNames = parentPharmacies.ToDictionary(pharmacy => pharmacy.Id, pharmacy => pharmacy.Name);
        var items = branches.Select(branch => MapListItem(branch, parentNames.GetValueOrDefault(branch.ParentPharmacyId)!)).ToList();

        var page = new PagedResponse<AdminPharmacyBranchListItemDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };

        return ServiceResult<PagedResponse<AdminPharmacyBranchListItemDto>>.Success(page, "Pharmacy branches retrieved successfully.");
    }

    public async Task<ServiceResult<AdminPharmacyBranchDetailsDto>> GetBranchDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var branch = await _branchRepository.GetByIdAsync(id, cancellationToken);
        if (branch is null)
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("Pharmacy branch was not found.", StatusCodes.Status404NotFound);

        var parentPharmacy = await _pharmacyRepository.GetByIdAsync(branch.ParentPharmacyId, cancellationToken);
        if (parentPharmacy is null)
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("Parent pharmacy was not found.", StatusCodes.Status404NotFound);

        return ServiceResult<AdminPharmacyBranchDetailsDto>.Success(MapDetails(branch, parentPharmacy), "Pharmacy branch details retrieved successfully.");
    }

    public Task<ServiceResult<AdminPharmacyBranchDetailsDto>> ApproveBranchAsync(Guid id, CancellationToken cancellationToken = default) =>
        ReviewBranchAsync(id, null, cancellationToken);

    public async Task<ServiceResult<AdminPharmacyBranchDetailsDto>> RejectBranchAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default)
    {
        var reason = request?.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
        {
            var errors = new Dictionary<string, string[]> { ["reason"] = ["Reason is required and must not exceed 1000 characters."] };
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        return await ReviewBranchAsync(id, reason, cancellationToken);
    }

    private async Task<ServiceResult<AdminPharmacyBranchDetailsDto>> ReviewBranchAsync(Guid id, string? rejectionReason, CancellationToken cancellationToken)
    {
        var adminResult = await GetCurrentSuperAdminAsync(cancellationToken);
        if (!adminResult.Succeeded)
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure(adminResult.Message, adminResult.StatusCode, adminResult.Errors);

        var branch = await _branchRepository.GetByIdAsync(id, cancellationToken);
        if (branch is null)
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("Pharmacy branch was not found.", StatusCodes.Status404NotFound);

        if (branch.ApprovalStatus != ApprovalState.Pending)
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("Only pending pharmacy branches can be approved or rejected.", StatusCodes.Status409Conflict);

        var parentPharmacy = await _pharmacyRepository.GetByIdAsync(branch.ParentPharmacyId, cancellationToken);
        if (parentPharmacy is null)
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("Parent pharmacy was not found.", StatusCodes.Status404NotFound);

        if (rejectionReason is null && !parentPharmacy.CanOperate())
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("The parent pharmacy must be active and approved before its branch can be approved.", StatusCodes.Status409Conflict);

        try
        {
            var previousStatus = branch.ApprovalStatus.ToString();
            var notificationMessage = rejectionReason is null
                ? $"Your pharmacy branch '{branch.Name}' has been approved and is now active."
                : $"Your pharmacy branch application '{branch.Name}' was rejected. Reason: {rejectionReason}";

            if (rejectionReason is null)
                branch.Approve(adminResult.Data!.Id);
            else
                branch.Reject(adminResult.Data!.Id, rejectionReason);

            await RecordAuditAsync(adminResult.Data.Id, rejectionReason is null ? "PharmacyBranchApproved" : "PharmacyBranchRejected", branch.Id, previousStatus, branch.ApprovalStatus.ToString(), rejectionReason, cancellationToken);
            await AddNotificationsAsync(parentPharmacy.Id, notificationMessage, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<AdminPharmacyBranchDetailsDto>.Failure("The pharmacy branch was reviewed by another admin. Refresh the details and try again.", StatusCodes.Status409Conflict);
        }

        var message = rejectionReason is null ? "Pharmacy branch approved successfully." : "Pharmacy branch rejected successfully.";
        return ServiceResult<AdminPharmacyBranchDetailsDto>.Success(MapDetails(branch, parentPharmacy), message);
    }

    private async Task<ServiceResult<Admin>> GetCurrentSuperAdminAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid adminId || adminId == Guid.Empty)
            return ServiceResult<Admin>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var admin = await _adminRepository.GetByIdAsync(adminId, cancellationToken);
        if (admin is null || !admin.IsSuperAdmin() || !admin.IsAccountActive())
            return ServiceResult<Admin>.Failure("Only an active SuperAdmin can review pharmacy branches.", StatusCodes.Status403Forbidden);

        return ServiceResult<Admin>.Success(admin, "SuperAdmin found.");
    }

    private Task RecordAuditAsync(Guid actorAdminId, string action, Guid branchId, string? beforeStatus, string? afterStatus, string? reason, CancellationToken cancellationToken) =>
        _auditLogs.AddAsync(AdminAuditLog.Create(actorAdminId, action, "PharmacyBranch", branchId, beforeStatus, afterStatus, reason, _currentUser.IpAddress), cancellationToken);

    private async Task AddNotificationsAsync(Guid parentPharmacyId, string message, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        await _notifications.AddNotificationAsync(Notification.CreateWhatsApp(parentPharmacyId, message, now), cancellationToken);
        await _notifications.AddNotificationAsync(Notification.CreateNotification(parentPharmacyId, NotificationType.InApp, message, now), cancellationToken);
    }

    private static AdminPharmacyBranchListItemDto MapListItem(PharmacyBranch branch, string parentPharmacyName) =>
        new()
        {
            Id = branch.Id,
            ParentPharmacyId = branch.ParentPharmacyId,
            ParentPharmacyName = parentPharmacyName,
            Name = branch.Name,
            Governorate = branch.Governorate,
            DistrictOrMarkaz = branch.DistrictOrMarkaz,
            ApprovalStatus = branch.ApprovalStatus,
            IsActive = branch.IsActive,
            CreatedAt = branch.CreatedAt
        };

    private static AdminPharmacyBranchDetailsDto MapDetails(PharmacyBranch branch, Pharmacy parentPharmacy) =>
        new()
        {
            Id = branch.Id,
            ParentPharmacyId = branch.ParentPharmacyId,
            ParentPharmacyName = parentPharmacy.Name,
            Name = branch.Name,
            OwnerPhone = branch.OwnerPhone,
            PurchasingManagerPhone = branch.PurchasingManagerPhone,
            WhatsappPhone = branch.WhatsappPhone,
            Governorate = branch.Governorate,
            DistrictOrMarkaz = branch.DistrictOrMarkaz,
            Street = branch.Street,
            LicensePhoto = branch.LicensePhoto,
            Location = new GeoPointDto { Latitude = branch.LocationPin.Y, Longitude = branch.LocationPin.X },
            ApprovalStatus = branch.ApprovalStatus,
            IsActive = branch.IsActive,
            ReviewedByAdminId = branch.ReviewedByAdminId,
            ReviewedAt = branch.ReviewedAt,
            RejectionReason = branch.RejectionReason,
            DeactivationReason = branch.DeactivationReason,
            CreatedAt = branch.CreatedAt,
            UpdatedAt = branch.UpdatedAt ?? branch.CreatedAt
        };

    private static Dictionary<string, string[]> ValidateAccountListQuery(AccountListQuery query)
    {
        var errors = new Dictionary<string, string[]>();
        if (query.PageNumber < 1)
            errors["pageNumber"] = ["Page number must be at least 1."];

        if (query.PageSize is < 1 or > 100)
            errors["pageSize"] = ["Page size must be between 1 and 100."];

        if (query.Status is { } status && !Enum.IsDefined(status))
            errors["status"] = ["Status must be Pending, Approved, or Rejected."];

        return errors;
    }
}
