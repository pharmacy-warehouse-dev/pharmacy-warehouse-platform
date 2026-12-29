using AutoMapper;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea;
using Pharmacy_Warehouse_Application.Enums;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    public sealed class AdminWarehouseService : IAdminWarehouseService
    {
        private readonly IImageStorageService _imageStorage;
        private readonly IAdminWarehouseRepository _repository;
        private readonly IIdentityUserService _identityUsers;
        private readonly ICurrentUserService _currentUser;
        private readonly ICancellableUnitOfWork _unitOfWork;
        private readonly ICancellableRepository<AdminAuditLog> _auditLogs;
        private readonly IRefreshTokenRepository _refreshTokens;

        public AdminWarehouseService(
            IAdminWarehouseRepository repository,
            IIdentityUserService identityUsers,
            ICurrentUserService currentUser,
            IImageStorageService imageStorage,
            ICancellableUnitOfWork unitOfWork,
            ICancellableRepository<AdminAuditLog> auditLogs,
            IRefreshTokenRepository refreshTokens)
        {
            _repository = repository;
            _identityUsers = identityUsers;
            _currentUser = currentUser;
            _imageStorage = imageStorage;
            _unitOfWork = unitOfWork;
            _auditLogs = auditLogs;
            _refreshTokens = refreshTokens;
        }

        public async Task<ServiceResult<PagedResponse<AdminWarehouseListItemDto>>> GetAllAsync(
            AdminWarehouseListQuery query,
            CancellationToken cancellationToken = default)
        {
            if (query is null)
                return ServiceResult<PagedResponse<AdminWarehouseListItemDto>>.Failure(
                    "Query parameters are required.", 400);
             if (query.PageNumber < 1)
             {
                return ServiceResult<PagedResponse<AdminWarehouseListItemDto>>.Failure(
                    "Validation failed.",
                    400,
                    new Dictionary<string, string[]>
                    {
                        ["pageNumber"] = ["Page number must be at least 1."]
                    });
             }

            if (query.PageSize < 1 || query.PageSize > 100)
            {
                return ServiceResult<PagedResponse<AdminWarehouseListItemDto>>.Failure(
                    "Validation failed.",
                    400,
                    new Dictionary<string, string[]>
                    {
                        ["pageSize"] = ["Page size must be between 1 and 100."]
                    });
            }

            if (query.Governorate?.Length > 100 ||
                query.Name?.Length > 200 ||
                query.Search?.Length > 200)
            {
                return ServiceResult<PagedResponse<AdminWarehouseListItemDto>>.Failure(
                    "Validation failed.",
                    400);
            }

             query.Status ??= ApprovalState.Pending;
            var result = await _repository.GetAllAsync(query, cancellationToken);
            return ServiceResult<PagedResponse<AdminWarehouseListItemDto>>.Success(
                result, "Warehouses retrieved successfully.");
        }

        public async Task<ServiceResult<AdminWarehouseDetailsDto>> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var warehouse = await _repository.GetDetailsByIdAsync(id, cancellationToken);
            if (warehouse is null)
                return ServiceResult<AdminWarehouseDetailsDto>.Failure("Warehouse was not found.", 404);

            return ServiceResult<AdminWarehouseDetailsDto>.Success(
                warehouse, "Warehouse retrieved successfully.");
        }

        public async Task<ServiceResult<AdminWarehouseDetailsDto>> CreateAsync(
             CreateWarehouseDto dto,
             CancellationToken cancellationToken = default)
        {
            var access = await AuthorizeSuperAdminAsync(cancellationToken);
            if (!access.IsAuthorized)
                return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                    access.Message!, access.StatusCode);

            if (dto?.User is null || dto.ServiceArea is null || dto.LicensePhoto is null)
                return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                    "Warehouse user, service area and license photo are required.", 400);

            var licensePhoto = dto.LicensePhoto;

            // Build, validate and approve the area through the existing domain-aware helper.
            string? licensePhotoKey = null;
            try
            {
                try
                {
                    licensePhotoKey = await _imageStorage.UploadPrescriptionAsync(
                        licensePhoto,
                        cancellationToken);
                }
                catch (InvalidDataException exception)
                {
                    return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                        "License photo validation failed.", 400,
                        new Dictionary<string, string[]> { ["licensePhoto"] = [exception.Message] });
                }

                var result = await _unitOfWork.ExecuteInTransactionAsync(async transactionCancellationToken =>
                {
                    Warehouse warehouse;
                    try
                    {
                        warehouse = Warehouse.CreateWarehouse(
                            dto.User.Email!, dto.User.PhoneNumber!, dto.User.FirstName!,
                            dto.User.LastName!, dto.Name!, licensePhotoKey!,
                            dto.Governorate, dto.Address, dto.OwnerPhone!, dto.WhatsappPhone!,
                            access.AdminId!.Value);
                    }
                    catch (ArgumentException exception)
                    {
                        return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                            "Warehouse validation failed.", 400,
                            new Dictionary<string, string[]> { ["warehouse"] = [exception.Message] });
                    }

                    var creation = await _identityUsers.CreateAsync(warehouse, dto.User.Password!);
                    if (!creation.Succeeded)
                    {
                        var (message, statusCode) = creation.Failure switch
                        {
                            IdentityUserOperationFailure.DuplicateEmail => ("Email is already in use.", 409),
                            IdentityUserOperationFailure.DuplicatePhone => ("Phone number is already in use.", 409),
                            _ => ("Warehouse account validation failed.", 400)
                        };
                        return ServiceResult<AdminWarehouseDetailsDto>.Failure(message, statusCode, creation.Errors);
                    }

                    try
                    {
                        // Pass the DTO and authenticated administrator to the helper's declared signature.
                        var serviceArea = CreateAndApproveServiceArea(
                            dto.ServiceArea,
                            warehouse,
                            access.AdminId!.Value);
                        await _repository.AddServiceAreaAsync(serviceArea, transactionCancellationToken);
                        await RecordAuditAsync(access.AdminId!.Value, "WarehouseCreated", "Warehouse", warehouse.Id, null, warehouse.ApprovalStatus.ToString(), null, transactionCancellationToken);
                        await _unitOfWork.SaveChangesAsync(transactionCancellationToken);
                    }
                    catch (ArgumentException exception)
                    {
                        return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                            "Service area validation failed.", 400,
                            new Dictionary<string, string[]> { ["serviceArea"] = [exception.Message] });
                    }
                    catch (InvalidOperationException exception)
                    {
                        return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                            "Service area validation failed.", 400,
                            new Dictionary<string, string[]> { ["serviceArea"] = [exception.Message] });
                    }

                    var details = await _repository.GetDetailsByIdAsync(warehouse.Id, transactionCancellationToken);
                    if (details is null)
                    {
                        return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                            "Created warehouse could not be retrieved.",
                            500);
                    }

                    return ServiceResult<AdminWarehouseDetailsDto>.Success(
                        details,
                        "Warehouse created successfully.",
                        201);
                }, result => result.Succeeded,
            cancellationToken
                );

                if (!result.Succeeded)
                    await CleanupLicensePhotoAsync(licensePhotoKey);

                return result;
            }
            catch
            {
                await CleanupLicensePhotoAsync(licensePhotoKey);
                throw;
            }
        }

        public async Task<ServiceResult<AdminWarehouseDetailsDto>> ApproveAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var access = await AuthorizeSuperAdminAsync(cancellationToken);
            if (!access.IsAuthorized)
                return ServiceResult<AdminWarehouseDetailsDto>.Failure(
                    access.Message!, access.StatusCode);

            var warehouse = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
            if (warehouse is null)
                return ServiceResult<AdminWarehouseDetailsDto>.Failure("Warehouse was not found.", 404);

            try
            {
                var previousStatus = warehouse.ApprovalStatus.ToString();
                warehouse.Approve(access.AdminId!.Value);
                await RecordAuditAsync(access.AdminId!.Value, "WarehouseApproved", "Warehouse", warehouse.Id, previousStatus, warehouse.ApprovalStatus.ToString(), null, cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                return ServiceResult<AdminWarehouseDetailsDto>.Failure(exception.Message, 409);
            }

            var notification = Notification.CreateWhatsApp(
                warehouse.Id,
                "Your warehouse account has been approved and is now active.",
                DateTimeOffset.UtcNow);
            await _repository.SaveChangesWithWhatsAppNotificationAsync(notification, cancellationToken);

            var details = await _repository.GetDetailsByIdAsync(id, cancellationToken);
            if (details is null)
                return ServiceResult<AdminWarehouseDetailsDto>.Failure("Warehouse was not found.", 404);

            return ServiceResult<AdminWarehouseDetailsDto>.Success(
                details, "Warehouse approved successfully.");
        }

        public async Task<ServiceResult<bool>> RejectAsync(
            Guid id,
            ReasonRequestDto dto,
            CancellationToken cancellationToken = default)
        {
            var access = await AuthorizeSuperAdminAsync(cancellationToken);
            if (!access.IsAuthorized)
                return ServiceResult<bool>.Failure(access.Message!, access.StatusCode);

            if (dto is null || string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length > 1000)
                return ServiceResult<bool>.Failure(
                    "A rejection reason of 1 to 1000 characters is required.",
                    400,
                    new Dictionary<string, string[]>
                    {
                        ["reason"] = ["Reason must not be empty and cannot exceed 1000 characters."]
                    });

            var warehouse = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
            if (warehouse is null)
                return ServiceResult<bool>.Failure("Warehouse was not found.", 404);

            try
            {
                var previousStatus = warehouse.ApprovalStatus.ToString();
                warehouse.Reject(access.AdminId!.Value, dto.Reason);
                await _refreshTokens.RevokeAllForUserAsync(warehouse.Id, cancellationToken);
                await RecordAuditAsync(access.AdminId!.Value, "WarehouseRejected", "Warehouse", warehouse.Id, previousStatus, warehouse.ApprovalStatus.ToString(), dto.Reason.Trim(), cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                return ServiceResult<bool>.Failure(exception.Message, 409);
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<bool>.Failure(exception.Message, 400);
            }

            var notification = Notification.CreateWhatsApp(
                warehouse.Id,
                $"Your warehouse registration was rejected. Reason: {dto.Reason.Trim()}",
                DateTimeOffset.UtcNow);
            await _repository.SaveChangesWithWhatsAppNotificationAsync(notification, cancellationToken);

            return ServiceResult<bool>.Success(true, "Warehouse rejected successfully.");
        }

        public async Task<ServiceResult<bool>> DeactivateAsync(
              Guid id,
              ReasonRequestDto dto,
              CancellationToken cancellationToken = default)
        {
            var access = await AuthorizeSuperAdminAsync(cancellationToken);
            if (!access.IsAuthorized)
                return ServiceResult<bool>.Failure(access.Message!, access.StatusCode);

            if (dto is null ||
                string.IsNullOrWhiteSpace(dto.Reason) ||
                dto.Reason.Trim().Length > 1000)
                return ServiceResult<bool>.Failure(
                    "A deactivation reason between 1 and 1000 characters is required.",
                    400,
                    new Dictionary<string, string[]>
                    {
                        ["reason"] = ["Reason must not be empty and cannot exceed 1000 characters."]
                    });

            var warehouse = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
            if (warehouse is null)
                return ServiceResult<bool>.Failure("Warehouse was not found.", 404);

            try
            {
                var previousStatus = warehouse.IsActive ? "Active" : "Inactive";
                warehouse.Deactivate(dto.Reason);
                SetWarehouseItemsAvailability(warehouse, isActive: false);
                await _refreshTokens.RevokeAllForUserAsync(warehouse.Id, cancellationToken);
                await RecordAuditAsync(access.AdminId!.Value, "WarehouseDeactivated", "Warehouse", warehouse.Id, previousStatus, "Inactive", dto.Reason.Trim(), cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                return ServiceResult<bool>.Failure(exception.Message, 409);
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<bool>.Failure(exception.Message, 400);
            }

            var notification = Notification.CreateWhatsApp(
                warehouse.Id,
                $"Your warehouse account has been deactivated. Reason: {dto.Reason.Trim()}",
                DateTimeOffset.UtcNow);
            await _repository.SaveChangesWithWhatsAppNotificationAsync(notification, cancellationToken);
            return ServiceResult<bool>.Success(true, "Warehouse deactivated successfully.");
        }


       
      
        public async Task<ServiceResult<bool>> ReactivateAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            var access = await AuthorizeSuperAdminAsync(cancellationToken);
            if (!access.IsAuthorized)
                return ServiceResult<bool>.Failure(access.Message!, access.StatusCode);

            var warehouse = await _repository.GetByIdForUpdateAsync(id, cancellationToken);
            if (warehouse is null)
                return ServiceResult<bool>.Failure("Warehouse was not found.", 404);

            try
            {
                var previousStatus = warehouse.IsActive ? "Active" : "Inactive";
                warehouse.Reactivate(); 
                SetWarehouseItemsAvailability(warehouse, isActive: true);

                await RecordAuditAsync(access.AdminId!.Value, "WarehouseReactivated", "Warehouse", warehouse.Id, previousStatus, "Active", null, cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                return ServiceResult<bool>.Failure(exception.Message, 409);
            }

            var notification = Notification.CreateWhatsApp(
                warehouse.Id,
                "Your warehouse account has been reactivated and access has been restored.",
                DateTimeOffset.UtcNow);
            await _repository.SaveChangesWithWhatsAppNotificationAsync(notification, cancellationToken);
            return ServiceResult<bool>.Success(true, "Warehouse reactivated successfully.");
        }
        // Deactivating a warehouse hides all its items; reactivating
        // brings them back. Items deleted from the warehouse system
        // keep their DeletedFromSource status either way. Items are
        // loaded by GetByIdForUpdateAsync (Include), and the changes
        // are saved with the warehouse in the same SaveChanges.
        private static void SetWarehouseItemsAvailability(
            Warehouse warehouse,
            bool isActive)
        {
            foreach (var item in warehouse.Items)
            {
                if (isActive)
                    item.Activate();
                else
                    item.Deactivate();
            }
        }
        private Task RecordAuditAsync(Guid actorAdminId, string action, string entityType, Guid entityId, string? beforeStatus, string? afterStatus, string? reason, CancellationToken cancellationToken) =>
            _auditLogs.AddAsync(AdminAuditLog.Create(actorAdminId, action, entityType, entityId, beforeStatus, afterStatus, reason, _currentUser.IpAddress), cancellationToken);

        private WarehouseServiceArea CreateAndApproveServiceArea(
    CreateWarehouseServiceAreaDto dto,
    Warehouse warehouse,
    Guid adminId)
        {
            // 1. Validate the DTO structure.
            if (dto.Rings is null ||
                dto.Rings.Count != 1 ||
                dto.Rings[0] is null ||
                dto.Rings[0].Count < 3)
            {
                throw new ArgumentException(
                    "A service area must contain exactly one ring with at least three points.");
            }

            // 2. Map DTO coordinates to Domain input.
            var points = dto.Rings[0].Select(point =>
            {
                if (point is null)
                    throw new ArgumentException("Service area coordinates cannot contain null points.");

                return (
                    Latitude: point.Latitude,
                    Longitude: point.Longitude
                );
            });

            // 3. Create the Domain Entity.
            // The Domain validates coordinates and creates the Polygon.
            var serviceArea = WarehouseServiceArea.CreateWarehouseServiceArea(
                Guid.NewGuid(),
                warehouse,
                points);

            // 4. Execute the Domain approval behavior.
            // The Domain checks warehouse ownership, warehouse status,
            // admin id, review state and polygon validity.
            serviceArea.Approve(warehouse, adminId);

            return serviceArea;
        }

        private async Task<SuperAdminAccessResult> AuthorizeSuperAdminAsync(
            CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated ||
                !_currentUser.UserId.HasValue ||
                _currentUser.UserId.Value == Guid.Empty)
            {
                return new SuperAdminAccessResult(
                    false, null, 401, "Authentication is required.");
            }

            var userId = _currentUser.UserId.Value;
            if (!await _repository.IsActiveSuperAdminAsync(userId, cancellationToken))
            {
                return new SuperAdminAccessResult(
                    false, null, 403, "Only an active SuperAdmin can manage warehouses.");
            }

            return new SuperAdminAccessResult(true, userId, 200, string.Empty);
        }

        private sealed record SuperAdminAccessResult(
            bool IsAuthorized,
            Guid? AdminId,
            int StatusCode,
            string? Message);
        private async Task CleanupLicensePhotoAsync(string? storageKey)
        {
            if (string.IsNullOrWhiteSpace(storageKey))
                return;

            try
            {
                await _imageStorage.DeleteAsync(storageKey, CancellationToken.None);
            }
            catch
            {
                // Cleanup must not hide the original validation or persistence failure.
            }
        }
  
    }
}
