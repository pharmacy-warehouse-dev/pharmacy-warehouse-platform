using AutoMapper;
using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Admin;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class AdminService : IAdminService
{
    private readonly ICancellableRepository<Pharmacy> _pharmacies;
    private readonly ICancellableRepository<Warehouse> _warehouses;
    private readonly ICancellableRepository<Admin> _admins;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;
    private readonly INotificationRepository _notifications;
    private readonly IPrescriptionRequestRepository _prescriptionRequests;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public AdminService(ICancellableRepository<Pharmacy> pharmacies, ICancellableRepository<Warehouse> warehouses, ICancellableRepository<Admin> admins, IMapper mapper, ICurrentUserService currentUser, INotificationRepository notifications, IPrescriptionRequestRepository prescriptionRequests, ICancellableUnitOfWork unitOfWork)
    {
        _pharmacies = pharmacies;
        _warehouses = warehouses;
        _admins = admins;
        _mapper = mapper;
        _currentUser = currentUser;
        _notifications = notifications;
        _prescriptionRequests = prescriptionRequests;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<AdminSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var pharmacyCounts = await GetApprovalCountsAsync(_pharmacies, cancellationToken);
        var warehouseCounts = await GetApprovalCountsAsync(_warehouses, cancellationToken);
        var adminCounts = await GetApprovalCountsAsync(_admins, cancellationToken);

        var summary = new AdminSummaryDto
        {
            PendingPharmacies = GetCount(pharmacyCounts, ApprovalState.Pending),
            ApprovedPharmacies = GetCount(pharmacyCounts, ApprovalState.Approved),
            RejectedPharmacies = GetCount(pharmacyCounts, ApprovalState.Rejected),
            PendingWarehouses = GetCount(warehouseCounts, ApprovalState.Pending),
            ApprovedWarehouses = GetCount(warehouseCounts, ApprovalState.Approved),
            RejectedWarehouses = GetCount(warehouseCounts, ApprovalState.Rejected),
            PendingAdmins = GetCount(adminCounts, ApprovalState.Pending),
            ApprovedAdmins = GetCount(adminCounts, ApprovalState.Approved),
            RejectedAdmins = GetCount(adminCounts, ApprovalState.Rejected)
        };

        return ServiceResult<AdminSummaryDto>.Success(summary, "Admin summary retrieved successfully.");
    }

    public async Task<ServiceResult<PagedResponse<AdminPharmacyListItemDto>>> GetPharmaciesAsync(AccountListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var validationErrors = ValidateAccountListQuery(query);
        if (validationErrors.Count > 0)
            return ServiceResult<PagedResponse<AdminPharmacyListItemDto>>.Failure("Validation failed.", StatusCodes.Status400BadRequest, validationErrors);

        var status = query.Status ?? ApprovalState.Pending;
        var pharmaciesQuery = _pharmacies.Query().Where(pharmacy => pharmacy.ApprovalStatus == status);

        if (!string.IsNullOrWhiteSpace(query.Governorate))
        {
            var governorate = query.Governorate.Trim().ToLower();
            pharmaciesQuery = pharmaciesQuery.Where(pharmacy => pharmacy.Governorate.ToLower() == governorate);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            pharmaciesQuery = pharmaciesQuery.Where(pharmacy =>
                pharmacy.Name.ToLower().Contains(search)
                || (pharmacy.Email != null && pharmacy.Email.ToLower().Contains(search))
                || (pharmacy.PhoneNumber != null && pharmacy.PhoneNumber.ToLower().Contains(search)));
        }

        var totalCount = await _pharmacies.CountAsync(pharmaciesQuery, cancellationToken);
        var skip = (int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue);
        var itemsQuery = pharmaciesQuery
            .OrderByDescending(pharmacy => pharmacy.CreatedAt)
            .ThenByDescending(pharmacy => pharmacy.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(pharmacy => new AdminPharmacyListItemDto
            {
                Id = pharmacy.Id,
                Name = pharmacy.Name,
                Email = pharmacy.Email!,
                PhoneNumber = pharmacy.PhoneNumber!,
                Governorate = pharmacy.Governorate,
                ApprovalStatus = pharmacy.ApprovalStatus,
                IsActive = pharmacy.IsActive,
                CreatedAt = pharmacy.CreatedAt
            });
        var items = await _pharmacies.ToListAsync(itemsQuery, cancellationToken);

        var page = new PagedResponse<AdminPharmacyListItemDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };

        return ServiceResult<PagedResponse<AdminPharmacyListItemDto>>.Success(page, "Pharmacies retrieved successfully.");
    }

    public async Task<ServiceResult<AdminPharmacyDetailDto>> GetPharmacyDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var pharmacy = await _pharmacies.GetByIdAsync(id, cancellationToken);
        if (pharmacy is null)
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Pharmacy was not found.", StatusCodes.Status404NotFound);

        return ServiceResult<AdminPharmacyDetailDto>.Success(MapPharmacyDetails(pharmacy), "Pharmacy details retrieved successfully.");
    }

    public Task<ServiceResult<AdminPharmacyDetailDto>> ApprovePharmacyAsync(Guid id, CancellationToken cancellationToken = default) => ReviewPharmacyAsync(id, null, cancellationToken);

    public async Task<ServiceResult<AdminPharmacyDetailDto>> RejectPharmacyAsync(Guid id, RejectAccountDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
        {
            var errors = new Dictionary<string, string[]> { ["reason"] = ["Reason is required and must not exceed 1000 characters."] };
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        return await ReviewPharmacyAsync(id, reason, cancellationToken);
    }

    public async Task<ServiceResult<AdminPharmacyStatusDto>> DeactivatePharmacyAsync(Guid id, DeactivateAccountDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reason = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
        {
            var errors = new Dictionary<string, string[]> { ["reason"] = ["Reason is required and must not exceed 1000 characters."] };
            return ServiceResult<AdminPharmacyStatusDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        return await SetPharmacyActiveStatusAsync(id, reason, true, cancellationToken);
    }

    public Task<ServiceResult<AdminPharmacyStatusDto>> ReactivatePharmacyAsync(Guid id, CancellationToken cancellationToken = default) => SetPharmacyActiveStatusAsync(id, null, false, cancellationToken);

    private async Task<ServiceResult<AdminPharmacyStatusDto>> SetPharmacyActiveStatusAsync(Guid id, string? deactivationReason, bool deactivate, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid adminId || adminId == Guid.Empty)
            return ServiceResult<AdminPharmacyStatusDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var pharmacy = await _pharmacies.GetByIdAsync(id, cancellationToken);
        if (pharmacy is null)
            return ServiceResult<AdminPharmacyStatusDto>.Failure("Pharmacy was not found.", StatusCodes.Status404NotFound);

        if (pharmacy.ApprovalStatus != ApprovalState.Approved)
            return ServiceResult<AdminPharmacyStatusDto>.Failure("Only approved pharmacies can be deactivated or reactivated.", StatusCodes.Status409Conflict);

        try
        {
            string notificationMessage;
            if (deactivate)
            {
                pharmacy.Deactivate(deactivationReason!);
                await _prescriptionRequests.CancelPendingOffersForPharmacyAsync(pharmacy.Id, cancellationToken);
                notificationMessage = $"Your pharmacy account '{pharmacy.Name}' has been deactivated. Reason: {deactivationReason}";
            }
            else
            {
                pharmacy.Reactivate();
                notificationMessage = $"Your pharmacy account '{pharmacy.Name}' has been reactivated. You can now use pharmacy services.";
            }

            await _notifications.AddNotificationAsync(Notification.CreateWhatsApp(pharmacy.Id, notificationMessage, DateTimeOffset.UtcNow), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<AdminPharmacyStatusDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<AdminPharmacyStatusDto>.Failure("The pharmacy status was changed by another admin. Refresh the details and try again.", StatusCodes.Status409Conflict);
        }

        var message = deactivate ? "Pharmacy deactivated successfully." : "Pharmacy reactivated successfully.";
        return ServiceResult<AdminPharmacyStatusDto>.Success(MapPharmacyStatus(pharmacy), message);
    }

    private async Task<ServiceResult<AdminPharmacyDetailDto>> ReviewPharmacyAsync(Guid id, string? rejectionReason, CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid adminId || adminId == Guid.Empty)
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var pharmacy = await _pharmacies.GetByIdAsync(id, cancellationToken);
        if (pharmacy is null)
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Pharmacy was not found.", StatusCodes.Status404NotFound);

        if (pharmacy.ApprovalStatus != ApprovalState.Pending)
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Only pending pharmacies can be approved or rejected.", StatusCodes.Status409Conflict);

        try
        {
            var notificationMessage = rejectionReason is null
                ? $"Your pharmacy account '{pharmacy.Name}' has been approved. You can now use pharmacy services."
                : $"Your pharmacy application '{pharmacy.Name}' was rejected. Reason: {rejectionReason}";

            if (rejectionReason is null)
                pharmacy.Approve(adminId);
            else
                pharmacy.Reject(adminId, rejectionReason);

            var notification = Notification.CreateWhatsApp(pharmacy.Id, notificationMessage, DateTimeOffset.UtcNow);
            await _notifications.AddNotificationAsync(notification, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<AdminPharmacyDetailDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<AdminPharmacyDetailDto>.Failure("The pharmacy was reviewed by another admin. Refresh the details and try again.", StatusCodes.Status409Conflict);
        }

        var message = rejectionReason is null ? "Pharmacy approved successfully." : "Pharmacy rejected successfully.";
        return ServiceResult<AdminPharmacyDetailDto>.Success(MapPharmacyDetails(pharmacy), message);
    }

    private static async Task<Dictionary<ApprovalState, int>> GetApprovalCountsAsync<TAccount>(ICancellableRepository<TAccount> repository, CancellationToken cancellationToken) where TAccount : User
    {
        var query = repository.Query()
            .GroupBy(account => account.ApprovalStatus)
            .Select(group => new ApprovalCount(group.Key, group.Count()));
        var counts = await repository.ToListAsync(query, cancellationToken);
        return counts.ToDictionary(accountCount => accountCount.Status, accountCount => accountCount.Count);
    }

    private static int GetCount(IReadOnlyDictionary<ApprovalState, int> counts, ApprovalState status) => counts.TryGetValue(status, out var count) ? count : 0;

    private AdminPharmacyDetailDto MapPharmacyDetails(Pharmacy pharmacy) => new()
    {
        User = _mapper.Map<ResponseUserDto>((User)pharmacy),
        Pharmacy = new PharmacyCurrentUserDetailsDto
        {
            Name = pharmacy.Name,
            OwnerPhone = pharmacy.OwnerPhone,
            PurchasingManagerPhone = pharmacy.PurchasingManagerPhone,
            WhatsappPhone = pharmacy.WhatsappPhone,
            Governorate = pharmacy.Governorate,
            DistrictOrMarkaz = pharmacy.DistrictOrMarkaz,
            Street = pharmacy.Street,
            LicensePhoto = pharmacy.LicensePhoto,
            Location = new GeoPointDto { Latitude = pharmacy.LocationPin.Y, Longitude = pharmacy.LocationPin.X },
            RejectionReason = pharmacy.RejectionReason,
            IsActive = pharmacy.IsActive,
            IsOwner = pharmacy.IsOwner,
            ParentPharmacyId = pharmacy.ParentPharmacyId,
            ReviewedByAdminId = pharmacy.ReviewedByAdminId,
            ReviewedAt = pharmacy.ReviewedAt,
            DeactivationReason = pharmacy.DeactivationReason
        }
    };

    private static AdminPharmacyStatusDto MapPharmacyStatus(Pharmacy pharmacy) => new()
    {
        Id = pharmacy.Id,
        IsActive = pharmacy.IsActive,
        DeactivationReason = pharmacy.DeactivationReason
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

    private sealed record ApprovalCount(ApprovalState Status, int Count);
}
