using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{

    // Admin control over a warehouse: commercial settings (feature
    // toggles, commission, minimum order) and its service-area
    // polygon. Every change is written to the audit trail with the
    // acting admin, the field, and the old and new values.
    public sealed class AdminWarehouseControlService
        : IAdminWarehouseControlService
    {
        private readonly IWarehousePortalRepository _repository;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public AdminWarehouseControlService(
            IWarehousePortalRepository repository,
            ICancellableUnitOfWork unitOfWork)
        {
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<WarehouseSettingsResponseDto>>
            UpdateSettingsAsync(
                ClaimsPrincipal principal,
                Guid warehouseId,
                UpdateWarehouseSettingsDto request,
                CancellationToken cancellationToken = default)
        {
            var adminIdResult = ResolveAdminId(principal);
            if (!adminIdResult.Succeeded)
                return ServiceResult<WarehouseSettingsResponseDto>.Failure(
                    adminIdResult.Message, adminIdResult.StatusCode);

            if (request is null || request.SearchVisible is null
                || request.CanReceiveOrders is null
                || request.CreditPurchaseEnabled is null
                || request.CommissionPercentage is null
                || request.MinOrderAmount is null)
                return ServiceResult<WarehouseSettingsResponseDto>.Failure(
                    "SearchVisible, CanReceiveOrders, CreditPurchaseEnabled, CommissionPercentage and MinOrderAmount are required.",
                    400);

            if (request.CommissionPercentage < 0
                || request.CommissionPercentage > 100
                || request.MinOrderAmount < 0)
                return ServiceResult<WarehouseSettingsResponseDto>.Failure(
                    "Commission must be between 0 and 100, and minimum order amount cannot be negative.",
                    400);

            var warehouse = await _repository.GetWarehouseByIdAsync(
                warehouseId, cancellationToken);
            if (warehouse is null)
                return ServiceResult<WarehouseSettingsResponseDto>.Failure(
                    "Warehouse was not found.", 404);

            // A warehouse that is not approved yet cannot be made
            // visible in search or allowed to receive orders.
            if (warehouse.ApprovalStatus != ApprovalState.Approved
                && (request.SearchVisible.Value || request.CanReceiveOrders.Value))
                return ServiceResult<WarehouseSettingsResponseDto>.Failure(
                    "The warehouse must be approved before search visibility or order intake can be enabled.",
                    409);

            var changes = new List<(string Field, string Old, string New)>();

            void Track(string field, object oldValue, object newValue)
            {
                var oldText = Format(oldValue);
                var newText = Format(newValue);
                if (oldText != newText)
                    changes.Add((field, oldText, newText));
            }

            Track(nameof(warehouse.SearchVisible),
                warehouse.SearchVisible, request.SearchVisible.Value);
            Track(nameof(warehouse.CanReceiveOrders),
                warehouse.CanReceiveOrders, request.CanReceiveOrders.Value);
            Track(nameof(warehouse.CreditPurchaseEnabled),
                warehouse.CreditPurchaseEnabled, request.CreditPurchaseEnabled.Value);
            Track(nameof(warehouse.CommissionPercentage),
                warehouse.CommissionPercentage, request.CommissionPercentage.Value);
            Track(nameof(warehouse.MinOrderAmount),
                warehouse.MinOrderAmount, request.MinOrderAmount.Value);

            if (request.SearchVisible.Value) warehouse.EnableSearch();
            else warehouse.DisableSearch();

            if (request.CanReceiveOrders.Value) warehouse.EnableOrderReceiving();
            else warehouse.DisableOrderReceiving();

            if (request.CreditPurchaseEnabled.Value) warehouse.EnableCreditPurchase();
            else warehouse.DisableCreditPurchase();

            warehouse.SetCommissionPercentage(request.CommissionPercentage.Value);
            warehouse.SetMinimumOrderAmount(request.MinOrderAmount.Value);

            // One audit row per changed field: who, what, old -> new,
            // and when (the row's CreatedAt).
            foreach (var change in changes)
            {
                await _repository.AddAuditLogAsync(
                    AdminAuditLog.Create(
                        adminIdResult.Data,
                        "UpdateWarehouseSettings",
                        nameof(Warehouse),
                        warehouse.Id,
                        beforeStatus: $"{change.Field}: {change.Old}",
                        afterStatus: $"{change.Field}: {change.New}"),
                    cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<WarehouseSettingsResponseDto>.Success(
                new WarehouseSettingsResponseDto
                {
                    WarehouseId = warehouse.Id,
                    SearchVisible = warehouse.SearchVisible,
                    CanReceiveOrders = warehouse.CanReceiveOrders,
                    CreditPurchaseEnabled = warehouse.CreditPurchaseEnabled,
                    CommissionPercentage = warehouse.CommissionPercentage,
                    MinOrderAmount = warehouse.MinOrderAmount
                },
                changes.Count == 0
                    ? "Warehouse settings are already up to date."
                    : "Warehouse settings updated successfully.");
        }

        public async Task<ServiceResult<WarehouseServiceAreaDetailsDto>>
            GetServiceAreaAsync(
                ClaimsPrincipal principal,
                Guid warehouseId,
                CancellationToken cancellationToken = default)
        {
            var adminIdResult = ResolveAdminId(principal);
            if (!adminIdResult.Succeeded)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    adminIdResult.Message, adminIdResult.StatusCode);

            var warehouse = await _repository.GetWarehouseByIdAsync(
                warehouseId, cancellationToken);
            if (warehouse is null)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    "Warehouse was not found.", 404);

            var serviceArea = await _repository.GetCurrentServiceAreaAsync(
                warehouseId, cancellationToken);
            if (serviceArea is null)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    "This warehouse has no service area yet.", 404);

            return ServiceResult<WarehouseServiceAreaDetailsDto>.Success(
                ToDto(serviceArea),
                "Warehouse service area retrieved successfully.");
        }

        public async Task<ServiceResult<WarehouseServiceAreaDetailsDto>>
            CreateServiceAreaAsync(
                ClaimsPrincipal principal,
                Guid warehouseId,
                UpsertWarehouseServiceAreaDto request,
                CancellationToken cancellationToken = default)
        {
            var adminIdResult = ResolveAdminId(principal);
            if (!adminIdResult.Succeeded)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    adminIdResult.Message, adminIdResult.StatusCode);

            var pointsResult = ValidatePolygon(request);
            if (!pointsResult.Succeeded)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    pointsResult.Message, pointsResult.StatusCode);

            var warehouse = await _repository.GetWarehouseByIdAsync(
                warehouseId, cancellationToken);
            if (warehouse is null)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    "Warehouse was not found.", 404);
           

            var existing = await _repository.GetCurrentServiceAreaAsync(
                warehouseId, cancellationToken);
            if (existing is not null && existing.IsActive)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    "This warehouse already has a service area. Use PUT to update it.",
                    409);

            if (!warehouse.IsActive||!warehouse.IsActiveUser)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    "Cannot create a service area for an inactive warehouse.",
                    409);

            WarehouseServiceArea serviceArea;
            try
            {
                // The admin draws and approves the polygon, so a
                // created area starts approved and active.
                serviceArea = WarehouseServiceArea.CreateWarehouseServiceArea(
                    Guid.NewGuid(), warehouse, pointsResult.Data!);
                serviceArea.Approve(warehouse, adminIdResult.Data);
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    exception.Message, 400);
            }

            await _repository.AddServiceAreaAsync(serviceArea, cancellationToken);
            await _repository.AddAuditLogAsync(
                AdminAuditLog.Create(
                    adminIdResult.Data,
                    "CreateWarehouseServiceArea",
                    nameof(WarehouseServiceArea),
                    serviceArea.Id,
                    beforeStatus: null,
                    afterStatus: $"WarehouseId: {warehouse.Id}; Approved"),
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<WarehouseServiceAreaDetailsDto>.Success(
                ToDto(serviceArea),
                "Warehouse service area created successfully.",
                statusCode: 201);
        }

        public async Task<ServiceResult<WarehouseServiceAreaDetailsDto>>
            UpdateServiceAreaAsync(
                ClaimsPrincipal principal,
                Guid warehouseId,
                UpsertWarehouseServiceAreaDto request,
                CancellationToken cancellationToken = default)
        {
            var adminIdResult = ResolveAdminId(principal);
            if (!adminIdResult.Succeeded)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    adminIdResult.Message, adminIdResult.StatusCode);

            var pointsResult = ValidatePolygon(request);
            if (!pointsResult.Succeeded)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    pointsResult.Message, pointsResult.StatusCode);

            var warehouse = await _repository.GetWarehouseByIdAsync(
                warehouseId, cancellationToken);
            if (warehouse is null)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    "Warehouse was not found.", 404);

            var serviceArea = await _repository.GetCurrentServiceAreaAsync(
                warehouseId, cancellationToken);

            // Sprint contract: PUT draws a new polygon or edits the
            // existing one, so no existing area means create it.
            if (serviceArea is null)
                return await CreateServiceAreaAsync(
                    principal, warehouseId, request, cancellationToken);

            if (!warehouse.IsActive)
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    "Cannot update the service area of an inactive warehouse.",
                    409);

            var oldPointCount = serviceArea.Polygon.ExteriorRing.NumPoints;

            try
            {
                // Domain rule: replace only while inactive, and any
                // geometry change resets the review. The admin is the
                // reviewer, so re-approve in the same operation.
                if (serviceArea.IsActive)
                    serviceArea.Deactivate();

                serviceArea.ReplacePolygon(pointsResult.Data!);
                serviceArea.Approve(warehouse, adminIdResult.Data);
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<WarehouseServiceAreaDetailsDto>.Failure(
                    exception.Message, 400);
            }

            await _repository.AddAuditLogAsync(
                AdminAuditLog.Create(
                    adminIdResult.Data,
                    "UpdateWarehouseServiceArea",
                    nameof(WarehouseServiceArea),
                    serviceArea.Id,
                    beforeStatus: $"PolygonPoints: {oldPointCount}",
                    afterStatus:
                        $"PolygonPoints: {serviceArea.Polygon.ExteriorRing.NumPoints}; Approved"),
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<WarehouseServiceAreaDetailsDto>.Success(
                ToDto(serviceArea),
                "Warehouse service area updated successfully.");
        }

        private static ServiceResult<List<(double Latitude, double Longitude)>>
            ValidatePolygon(UpsertWarehouseServiceAreaDto request)
        {
            if (request?.Polygon is null || request.Polygon.Count < 3)
                return ServiceResult<List<(double, double)>>.Failure(
                    "A service area requires at least three points.", 400);

            if (request.Polygon.Any(point => point is null
                    || point.Latitude is < -90 or > 90
                    || point.Longitude is < -180 or > 180))
                return ServiceResult<List<(double, double)>>.Failure(
                    "Service area coordinates are out of range.", 400);

            return ServiceResult<List<(double, double)>>.Success(
                request.Polygon
                    .Select(point => (point.Latitude, point.Longitude))
                    .ToList(),
                string.Empty);
        }

        private static ServiceResult<Guid> ResolveAdminId(
            ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return ServiceResult<Guid>.Failure(
                    "Authentication is required.", 401);

            if (!principal.IsInRole(UserType.Admin.ToString()))
                return ServiceResult<Guid>.Failure(
                    "Only an admin can manage warehouses.", 403);

            var claim = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(claim, out var adminId) || adminId == Guid.Empty)
                return ServiceResult<Guid>.Failure(
                    "The authenticated admin identity is invalid.", 401);

            return ServiceResult<Guid>.Success(adminId, string.Empty);
        }

        private static string Format(object value)
            => value switch
            {
                bool flag => flag ? "true" : "false",
                decimal number => number.ToString(
                    "0.##", CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            };

        internal static WarehouseServiceAreaDetailsDto ToDto(
            WarehouseServiceArea serviceArea)
            => new()
            {
                Id = serviceArea.Id,
                WarehouseId = serviceArea.WarehouseId,
                Polygon = serviceArea.Polygon.ExteriorRing.Coordinates
                    .Select(coordinate => new GeoCoordinateDto
                    {
                        Latitude = coordinate.Y,
                        Longitude = coordinate.X
                    })
                    .ToArray(),
                ReviewStatus = !string.IsNullOrWhiteSpace(
                        serviceArea.RejectionReason)
                    ? "Rejected"
                    : serviceArea.ReviewedAt.HasValue
                        ? "Approved"
                        : "Pending",
                IsActive = serviceArea.IsActive,
                ReviewedByAdminId = serviceArea.ReviewedByAdminId,
                ReviewedAt = serviceArea.ReviewedAt,
                RejectionReason = serviceArea.RejectionReason,
                CreatedAt = serviceArea.CreatedAt,
                UpdatedAt = serviceArea.UpdatedAt
            };
    }
}
