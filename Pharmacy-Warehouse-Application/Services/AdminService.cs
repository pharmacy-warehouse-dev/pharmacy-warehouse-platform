using AutoMapper;
using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Enums;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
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
    private readonly ICancellableRepository<AdminAuditLog> _auditLogs;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;
    private readonly IIdentityUserService _identityUsers;
    private readonly INotificationRepository _notifications;
    private readonly IPrescriptionRequestRepository _prescriptionRequests;
    private readonly ICancellableUnitOfWork _unitOfWork;
    private readonly IRefreshTokenRepository _refreshTokens;

    public AdminService(ICancellableRepository<Pharmacy> pharmacies, ICancellableRepository<Warehouse> warehouses,
        ICancellableRepository<Admin> admins, ICancellableRepository<AdminAuditLog> auditLogs, IMapper mapper, ICurrentUserService currentUser, IIdentityUserService identityUsers,
        INotificationRepository notifications, IPrescriptionRequestRepository prescriptionRequests, ICancellableUnitOfWork unitOfWork, IRefreshTokenRepository refreshTokens)
    {
        _pharmacies = pharmacies;
        _warehouses = warehouses;
        _admins = admins;
        _auditLogs = auditLogs;
        _mapper = mapper;
        _currentUser = currentUser;
        _identityUsers = identityUsers;
        _notifications = notifications;
        _prescriptionRequests = prescriptionRequests;
        _unitOfWork = unitOfWork;
        _refreshTokens = refreshTokens;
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

    public async Task<ServiceResult<PagedResponse<AuditLogItemDto>>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken = default)
    {
        if (query is null)
            return ServiceResult<PagedResponse<AuditLogItemDto>>.Failure("Query parameters are required.", StatusCodes.Status400BadRequest);

        var validationErrors = ValidateAuditLogQuery(query);
        if (validationErrors.Count > 0)
            return ServiceResult<PagedResponse<AuditLogItemDto>>.Failure("Validation failed.", StatusCodes.Status400BadRequest, validationErrors);

        var logsQuery = _auditLogs.Query();
        if (query.ActorId is { } actorId)
            logsQuery = logsQuery.Where(log => log.ActorAdminId == actorId);

        if (query.EntityId is { } entityId)
            logsQuery = logsQuery.Where(log => log.EntityId == entityId);

        if (!string.IsNullOrWhiteSpace(query.EntityType))
        {
            var entityType = query.EntityType.Trim();
            logsQuery = logsQuery.Where(log => log.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            var action = query.Action.Trim();
            logsQuery = logsQuery.Where(log => log.Action == action);
        }

        if (query.From is { } from)
        {
            var fromUtc = from.UtcDateTime;
            logsQuery = logsQuery.Where(log => log.CreatedAt >= fromUtc);
        }

        if (query.To is { } to)
        {
            var toUtc = to.UtcDateTime;
            logsQuery = logsQuery.Where(log => log.CreatedAt <= toUtc);
        }

        var totalCount = await _auditLogs.CountAsync(logsQuery, cancellationToken);
        var skip = (int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue);
        var itemsQuery = logsQuery
            .OrderByDescending(log => log.CreatedAt)
            .ThenByDescending(log => log.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(log => new AuditLogItemDto
            {
                Id = log.Id,
                ActorAdminId = log.ActorAdminId,
                Action = log.Action,
                EntityType = log.EntityType,
                EntityId = log.EntityId,
                BeforeStatus = log.BeforeStatus,
                AfterStatus = log.AfterStatus,
                Reason = log.Reason,
                IpAddress = log.IpAddress,
                CreatedAt = log.CreatedAt
            });
        var items = await _auditLogs.ToListAsync(itemsQuery, cancellationToken);

        var page = new PagedResponse<AuditLogItemDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };

        return ServiceResult<PagedResponse<AuditLogItemDto>>.Success(page, "Audit logs retrieved successfully.");
    }

    public async Task<ServiceResult<PagedResponse<AdminAccountDto>>> GetAdminsAsync(AdminAccountListQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var validationErrors = ValidateAdminAccountListQuery(query);
        if (validationErrors.Count > 0)
            return ServiceResult<PagedResponse<AdminAccountDto>>.Failure("Validation failed.", StatusCodes.Status400BadRequest, validationErrors);

        var adminsQuery = _admins.Query();
        if (query.Status is { } status)
            adminsQuery = adminsQuery.Where(admin => admin.ApprovalStatus == status);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();
            adminsQuery = adminsQuery.Where(admin =>
                admin.FirstName.ToLower().Contains(search)
                || admin.LastName.ToLower().Contains(search)
                || (admin.FirstName + " " + admin.LastName).ToLower().Contains(search)
                || (admin.Email != null && admin.Email.ToLower().Contains(search))
                || (admin.PhoneNumber != null && admin.PhoneNumber.ToLower().Contains(search)));
        }

        var totalCount = await _admins.CountAsync(adminsQuery, cancellationToken);
        var skip = (int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue);
        var itemsQuery = adminsQuery
            .OrderByDescending(admin => admin.CreatedAt)
            .ThenByDescending(admin => admin.Id)
            .Skip(skip)
            .Take(query.PageSize);
        var admins = await _admins.ToListAsync(itemsQuery, cancellationToken);
        var items = admins.Select(MapAdminAccount).ToList();

        var page = new PagedResponse<AdminAccountDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };

        return ServiceResult<PagedResponse<AdminAccountDto>>.Success(page, "Admins retrieved successfully.");
    }

    public async Task<ServiceResult<AdminAccountDetailsDto>> GetAdminDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var admin = await _admins.GetByIdAsync(id, cancellationToken);
        if (admin is null)
            return ServiceResult<AdminAccountDetailsDto>.Failure("Admin was not found.", StatusCodes.Status404NotFound);

        return ServiceResult<AdminAccountDetailsDto>.Success(MapAdminAccountDetails(admin), "Admin details retrieved successfully.");
    }

    public async Task<ServiceResult<AdminAccountDto>> CreateAdminAsync(CreateAdminDto dto, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid actingAdminId || actingAdminId == Guid.Empty)
            return ServiceResult<AdminAccountDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var actingAdmin = await _admins.GetByIdAsync(actingAdminId, cancellationToken);
        if (actingAdmin is null || !actingAdmin.IsSuperAdmin() || !actingAdmin.IsAccountActive())
            return ServiceResult<AdminAccountDto>.Failure("Only an active SuperAdmin can create admin accounts.", StatusCodes.Status403Forbidden);

        if (dto?.User is null)
        {
            var errors = new Dictionary<string, string[]> { ["user"] = ["Admin user details are required."] };
            return ServiceResult<AdminAccountDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        if (!Enum.IsDefined(dto.Role))
        {
            var errors = new Dictionary<string, string[]> { ["role"] = ["Choose a valid admin role."] };
            return ServiceResult<AdminAccountDto>.Failure("Admin role is invalid.", StatusCodes.Status400BadRequest, errors);
        }

        Admin admin;
        try
        {
            admin = new Admin(dto.User.Email!, dto.User.PhoneNumber, dto.User.FirstName, dto.User.LastName, dto.Role);
            admin.Approve(actingAdminId);
        }
        catch (ArgumentException exception)
        {
            var errors = new Dictionary<string, string[]> { ["admin"] = [exception.Message] };
            return ServiceResult<AdminAccountDto>.Failure("Admin validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async transactionCancellationToken =>
        {
            var creation = await _identityUsers.CreateAsync(admin, dto.User.Password);
            if (!creation.Succeeded)
            {
                var (message, statusCode) = creation.Failure switch
                {
                    IdentityUserOperationFailure.DuplicateEmail => ("Email is already in use.", StatusCodes.Status409Conflict),
                    IdentityUserOperationFailure.DuplicatePhone => ("Phone number is already in use.", StatusCodes.Status409Conflict),
                    _ => ("Admin account validation failed.", StatusCodes.Status400BadRequest)
                };

                return ServiceResult<AdminAccountDto>.Failure(message, statusCode, creation.Errors);
            }

            await RecordAuditAsync(actingAdminId, "AdminCreated", "Admin", admin.Id, null, admin.ApprovalStatus.ToString(), null, transactionCancellationToken);
            await _unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ServiceResult<AdminAccountDto>.Success(MapAdminAccount(admin), "Admin account created successfully.", StatusCodes.Status201Created);
        }, result => result.Succeeded, cancellationToken);
    }

    public Task<ServiceResult<AdminAccountDetailsDto>> ApproveAdminAsync(Guid id, CancellationToken cancellationToken = default) => ReviewAdminAsync(id, null, cancellationToken);

    public async Task<ServiceResult<AdminAccountDetailsDto>> RejectAdminAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 1000)
        {
            var errors = new Dictionary<string, string[]> { ["reason"] = ["Reason is required and must not exceed 1000 characters."] };
            return ServiceResult<AdminAccountDetailsDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        return await ReviewAdminAsync(id, request.Reason.Trim(), cancellationToken);
    }

    public async Task<ServiceResult<AdminAccountDetailsDto>> ChangeAdminRoleAsync(
        Guid id,
        ChangeAdminRoleDto request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated ||
            _currentUser.UserId is not Guid actingAdminId ||
            actingAdminId == Guid.Empty)
        {
            return ServiceResult<AdminAccountDetailsDto>.Failure(
                "Authentication is required.",
                StatusCodes.Status401Unauthorized);
        }

        if (request is null || !Enum.IsDefined(request.Role))
        {
            var errors = new Dictionary<string, string[]>
            {
                ["role"] = ["Choose a valid admin role."]
            };

            return ServiceResult<AdminAccountDetailsDto>.Failure(
                "Admin role is invalid.",
                StatusCodes.Status400BadRequest,
                errors);
        }

        try
        {
             return await _unitOfWork.ExecuteInSerializableTransactionAsync(
                async transactionCancellationToken =>
                {
                    var actingAdmin = await _admins.GetByIdAsync(
                        actingAdminId,
                        transactionCancellationToken);

                    if (actingAdmin is null ||
                        !actingAdmin.IsSuperAdmin() ||
                        !actingAdmin.IsAccountActive())
                    {
                        return ServiceResult<AdminAccountDetailsDto>.Failure(
                            "Only an active SuperAdmin can change admin roles.",
                            StatusCodes.Status403Forbidden);
                    }

                    var admin = await _admins.GetByIdAsync(
                        id,
                        transactionCancellationToken);

                    if (admin is null)
                    {
                        return ServiceResult<AdminAccountDetailsDto>.Failure(
                            "Admin was not found.",
                            StatusCodes.Status404NotFound);
                    }

               
                    if (admin.Role == request.Role)
                    {
                        return ServiceResult<AdminAccountDetailsDto>.Success(
                            MapAdminAccountDetails(admin),
                            "Admin role changed successfully.");
                    }

                    if (admin.Id == actingAdminId)
                    {
                        return ServiceResult<AdminAccountDetailsDto>.Failure(
                            "A SuperAdmin cannot demote their own account.",
                            StatusCodes.Status409Conflict);
                    }

                    if (admin.IsSuperAdmin() &&
                        admin.IsAccountActive() &&
                        request.Role != AdminRole.SuperAdmin &&
                        await CountActiveSuperAdminsAsync(
                            transactionCancellationToken) <= 1)
                    {
                        return ServiceResult<AdminAccountDetailsDto>.Failure(
                            "The last active SuperAdmin cannot be demoted.",
                            StatusCodes.Status409Conflict);
                    }

                    var previousRole = admin.Role.ToString();

                    try
                    {
                        admin.ChangeRole(request.Role);
                    }
                    catch (ArgumentException exception)
                    {
                        var errors = new Dictionary<string, string[]>
                        {
                            ["role"] = [exception.Message]
                        };

                        return ServiceResult<AdminAccountDetailsDto>.Failure(
                            "Admin role is invalid.",
                            StatusCodes.Status400BadRequest,
                            errors);
                    }

                     await _refreshTokens.RevokeAllForUserAsync(
                        admin.Id,
                        transactionCancellationToken);

                     await RecordAuditAsync(
                        actingAdminId,
                        "AdminRoleChanged",
                        "Admin",
                        admin.Id,
                        previousRole,
                        admin.Role.ToString(),
                        null,
                        transactionCancellationToken);

                     await _unitOfWork.SaveChangesAsync(
                        transactionCancellationToken);

                    return ServiceResult<AdminAccountDetailsDto>.Success(
                        MapAdminAccountDetails(admin),
                        "Admin role changed successfully.");
                },
                result => result.Succeeded,
                cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<AdminAccountDetailsDto>.Failure(
                "The admin role was changed by another SuperAdmin. Refresh and try again.",
                StatusCodes.Status409Conflict);
        }
    }
    public async Task<ServiceResult<AdminAccountStatusDto>> DeactivateAdminAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid actingAdminId || actingAdminId == Guid.Empty)
            return ServiceResult<AdminAccountStatusDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        if (request is null || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 1000)
        {
            var errors = new Dictionary<string, string[]> { ["reason"] = ["Reason is required and must not exceed 1000 characters."] };
            return ServiceResult<AdminAccountStatusDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        try
        {
            // Serializable so the last-SuperAdmin count and the deactivation are atomic:
            // two SuperAdmins deactivating each other concurrently cannot both commit.
            return await _unitOfWork.ExecuteInSerializableTransactionAsync(async transactionCancellationToken =>
            {
                var actingAdmin = await _admins.GetByIdAsync(actingAdminId, transactionCancellationToken);
                if (actingAdmin is null || !actingAdmin.IsSuperAdmin() || !actingAdmin.IsAccountActive())
                    return ServiceResult<AdminAccountStatusDto>.Failure("Only an active SuperAdmin can deactivate admin accounts.", StatusCodes.Status403Forbidden);

                var admin = await _admins.GetByIdAsync(id, transactionCancellationToken);
                if (admin is null)
                    return ServiceResult<AdminAccountStatusDto>.Failure("Admin was not found.", StatusCodes.Status404NotFound);

                if (admin.Id == actingAdminId)
                    return ServiceResult<AdminAccountStatusDto>.Failure("A SuperAdmin cannot deactivate their own account.", StatusCodes.Status409Conflict);

                if (admin.IsSuperAdmin() && admin.IsAccountActive() &&
                    await CountActiveSuperAdminsAsync(transactionCancellationToken) <= 1)
                    return ServiceResult<AdminAccountStatusDto>.Failure("The last active SuperAdmin cannot be deactivated.", StatusCodes.Status409Conflict);

                try
                {
                    var previousStatus = admin.IsActiveUser ? "Active" : "Inactive";
                    admin.Deactivate(request.Reason.Trim());
                    await _refreshTokens.RevokeAllForUserAsync(admin.Id, transactionCancellationToken);
                    await RecordAuditAsync(actingAdminId, "AdminDeactivated", "Admin", admin.Id, previousStatus, "Inactive", request.Reason.Trim(), transactionCancellationToken);
                    await _unitOfWork.SaveChangesAsync(transactionCancellationToken);
                }
                catch (InvalidOperationException exception)
                {
                    return ServiceResult<AdminAccountStatusDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
                }
                catch (ArgumentException exception)
                {
                    var errors = new Dictionary<string, string[]> { ["reason"] = [exception.Message] };
                    return ServiceResult<AdminAccountStatusDto>.Failure("Admin deactivation validation failed.", StatusCodes.Status400BadRequest, errors);
                }

                return ServiceResult<AdminAccountStatusDto>.Success(MapAdminAccountStatus(admin), "Admin deactivated successfully.");
            }, result => result.Succeeded, cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<AdminAccountStatusDto>.Failure("The admin status changed by another SuperAdmin. Refresh and try again.", StatusCodes.Status409Conflict);
        }
    }

    private Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) =>
        _admins.CountAsync(_admins.Query().Where(candidate =>
            candidate.Role == AdminRole.SuperAdmin &&
            candidate.IsActiveUser &&
            candidate.ApprovalStatus == ApprovalState.Approved), cancellationToken);

    public async Task<ServiceResult<AdminAccountStatusDto>> ReactivateAdminAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid actingAdminId || actingAdminId == Guid.Empty)
            return ServiceResult<AdminAccountStatusDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var actingAdmin = await _admins.GetByIdAsync(actingAdminId, cancellationToken);
        if (actingAdmin is null || !actingAdmin.IsSuperAdmin() || !actingAdmin.IsAccountActive())
            return ServiceResult<AdminAccountStatusDto>.Failure("Only an active SuperAdmin can reactivate admin accounts.", StatusCodes.Status403Forbidden);

        var admin = await _admins.GetByIdAsync(id, cancellationToken);
        if (admin is null)
            return ServiceResult<AdminAccountStatusDto>.Failure("Admin was not found.", StatusCodes.Status404NotFound);

        try
        {
            var previousStatus = admin.IsActiveUser ? "Active" : "Inactive";
            admin.Reactivate();
            await RecordAuditAsync(actingAdminId, "AdminReactivated", "Admin", admin.Id, previousStatus, "Active", null, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<AdminAccountStatusDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<AdminAccountStatusDto>.Failure("The admin status changed by another SuperAdmin. Refresh and try again.", StatusCodes.Status409Conflict);
        }

        return ServiceResult<AdminAccountStatusDto>.Success(MapAdminAccountStatus(admin), "Admin reactivated successfully.");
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

    public async Task<ServiceResult<AdminPharmacyDetailDto>> RejectPharmacyAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default)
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

    public async Task<ServiceResult<AdminPharmacyStatusDto>> DeactivatePharmacyAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default)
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

    public async Task<ServiceResult<AdminPharmacyDetailDto>> SetPharmacyCreditEligibilityAsync(Guid id, UpdateCreditEligibilityDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_currentUser.UserId is not Guid adminId || adminId == Guid.Empty)
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        if (request.CreditEligible is not bool creditEligible)
        {
            var errors = new Dictionary<string, string[]> { ["creditEligible"] = ["Credit eligibility is required."] };
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        var pharmacy = await _pharmacies.GetByIdAsync(id, cancellationToken);
        if (pharmacy is null)
            return ServiceResult<AdminPharmacyDetailDto>.Failure("Pharmacy was not found.", StatusCodes.Status404NotFound);

        if (pharmacy.CreditEligible != creditEligible)
        {
            try
            {
                var previousStatus = pharmacy.CreditEligible ? "CreditEligible" : "NotCreditEligible";
                pharmacy.SetCreditEligibility(creditEligible);
                await RecordAuditAsync(adminId, "PharmacyCreditEligibilityChanged", "Pharmacy", pharmacy.Id, previousStatus, creditEligible ? "CreditEligible" : "NotCreditEligible", null, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<AdminPharmacyDetailDto>.Failure("The pharmacy was changed by another admin. Refresh the details and try again.", StatusCodes.Status409Conflict);
            }
        }

        return ServiceResult<AdminPharmacyDetailDto>.Success(MapPharmacyDetails(pharmacy), "Pharmacy credit eligibility updated successfully.");
    }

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
            var previousStatus = pharmacy.IsActive ? "Active" : "Inactive";
            string notificationMessage;
            if (deactivate)
            {
                pharmacy.Deactivate(deactivationReason!);
                await _refreshTokens.RevokeAllForUserAsync(pharmacy.Id, cancellationToken);
                await _prescriptionRequests.CancelPendingOffersForPharmacyAsync(pharmacy.Id, cancellationToken);
                notificationMessage = $"Your pharmacy account '{pharmacy.Name}' has been deactivated. Reason: {deactivationReason}";
            }
            else
            {
                pharmacy.Reactivate();
                notificationMessage = $"Your pharmacy account '{pharmacy.Name}' has been reactivated. You can now use pharmacy services.";
            }

            await RecordAuditAsync(adminId, deactivate ? "PharmacyDeactivated" : "PharmacyReactivated", "Pharmacy", pharmacy.Id, previousStatus, pharmacy.IsActive ? "Active" : "Inactive", deactivate ? deactivationReason : null, cancellationToken);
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
            var previousStatus = pharmacy.ApprovalStatus.ToString();
            var notificationMessage = rejectionReason is null
                ? $"Your pharmacy account '{pharmacy.Name}' has been approved. You can now use pharmacy services."
                : $"Your pharmacy application '{pharmacy.Name}' was rejected. Reason: {rejectionReason}";

            if (rejectionReason is null)
                pharmacy.Approve(adminId);
            else
            {
                pharmacy.Reject(adminId, rejectionReason);
                await _refreshTokens.RevokeAllForUserAsync(pharmacy.Id, cancellationToken);
            }

            await RecordAuditAsync(adminId, rejectionReason is null ? "PharmacyApproved" : "PharmacyRejected", "Pharmacy", pharmacy.Id, previousStatus, pharmacy.ApprovalStatus.ToString(), rejectionReason, cancellationToken);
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

    private async Task<ServiceResult<AdminAccountDetailsDto>> ReviewAdminAsync(Guid id, string? rejectionReason, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid actingAdminId || actingAdminId == Guid.Empty)
            return ServiceResult<AdminAccountDetailsDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var actingAdmin = await _admins.GetByIdAsync(actingAdminId, cancellationToken);
        if (actingAdmin is null || !actingAdmin.IsSuperAdmin() || !actingAdmin.IsAccountActive())
            return ServiceResult<AdminAccountDetailsDto>.Failure("Only an active SuperAdmin can review admin accounts.", StatusCodes.Status403Forbidden);

        var admin = await _admins.GetByIdAsync(id, cancellationToken);
        if (admin is null)
            return ServiceResult<AdminAccountDetailsDto>.Failure("Admin was not found.", StatusCodes.Status404NotFound);

        if (admin.ApprovalStatus != ApprovalState.Pending)
            return ServiceResult<AdminAccountDetailsDto>.Failure("Only pending admins can be approved or rejected.", StatusCodes.Status409Conflict);

        try
        {
            var previousStatus = admin.ApprovalStatus.ToString();
            if (rejectionReason is null)
                admin.Approve(actingAdminId);
            else
            {
                admin.Reject(actingAdminId, rejectionReason);
                await _refreshTokens.RevokeAllForUserAsync(admin.Id, cancellationToken);
            }

            await RecordAuditAsync(actingAdminId, rejectionReason is null ? "AdminApproved" : "AdminRejected", "Admin", admin.Id, previousStatus, admin.ApprovalStatus.ToString(), rejectionReason, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<AdminAccountDetailsDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ArgumentException exception)
        {
            var errors = new Dictionary<string, string[]> { ["reason"] = [exception.Message] };
            return ServiceResult<AdminAccountDetailsDto>.Failure("Admin review validation failed.", StatusCodes.Status400BadRequest, errors);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<AdminAccountDetailsDto>.Failure("The admin was reviewed by another SuperAdmin. Refresh and try again.", StatusCodes.Status409Conflict);
        }

        var message = rejectionReason is null ? "Admin approved successfully." : "Admin rejected successfully.";
        return ServiceResult<AdminAccountDetailsDto>.Success(MapAdminAccountDetails(admin), message);
    }

    private Task RecordAuditAsync(Guid actorAdminId, string action, string entityType, Guid entityId, string? beforeStatus, string? afterStatus, string? reason, CancellationToken cancellationToken) =>
        _auditLogs.AddAsync(AdminAuditLog.Create(actorAdminId, action, entityType, entityId, beforeStatus, afterStatus, reason, _currentUser.IpAddress), cancellationToken);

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
            CreditEligible = pharmacy.CreditEligible,
            ReviewedByAdminId = pharmacy.ReviewedByAdminId,
            ReviewedAt = pharmacy.ReviewedAt,
            DeactivationReason = pharmacy.DeactivationReason
        }
    };

    private AdminAccountDto MapAdminAccount(Admin admin) => new()
    {
        User = _mapper.Map<ResponseUserDto>((User)admin),
        Role = admin.Role
    };

    private AdminAccountDetailsDto MapAdminAccountDetails(Admin admin) => new()
    {
        User = _mapper.Map<ResponseUserDto>((User)admin),
        Role = admin.Role,
        ReviewedByAdminId = admin.ReviewedByAdminId,
        RejectionReason = admin.RejectionReason,
        DeactivationReason = admin.DeactivationReason,
        ReviewedAt = admin.ReviewedAt
    };

    private static AdminAccountStatusDto MapAdminAccountStatus(Admin admin) => new()
    {
        Id = admin.Id,
        IsActiveUser = admin.IsActiveUser,
        ApprovalStatus = admin.ApprovalStatus,
        DeactivationReason = admin.DeactivationReason
    };

    private static AdminPharmacyStatusDto MapPharmacyStatus(Pharmacy pharmacy) => new()
    {
        Id = pharmacy.Id,
        IsActive = pharmacy.IsActive,
        DeactivationReason = pharmacy.DeactivationReason
    };

    private static Dictionary<string, string[]> ValidateAuditLogQuery(AuditLogQuery query)
    {
        var errors = new Dictionary<string, string[]>();
        if (query.PageNumber < 1)
            errors["pageNumber"] = ["Page number must be at least 1."];

        if (query.PageSize is < 1 or > 100)
            errors["pageSize"] = ["Page size must be between 1 and 100."];

        if (query.From is { } from && query.To is { } to && from > to)
            errors["to"] = ["The to date must be later than or equal to the from date."];

        if (query.EntityType?.Length > 100)
            errors["entityType"] = ["Entity type cannot exceed 100 characters."];

        if (query.Action?.Length > 100)
            errors["action"] = ["Action cannot exceed 100 characters."];

        return errors;
    }

    private static Dictionary<string, string[]> ValidateAdminAccountListQuery(AdminAccountListQuery query)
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
