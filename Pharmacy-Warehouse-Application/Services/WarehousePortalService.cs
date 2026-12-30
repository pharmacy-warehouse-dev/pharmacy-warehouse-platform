using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.warehouseitemdtos;
using Pharmacy_Warehouse_Application.Interfaces.admin_warehouse;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    // Warehouse portal inventory. The warehouse identity always comes
    // from the JWT claim, never from the request, so a warehouse can
    // only see and edit its own items.
    public sealed class WarehousePortalService : IWarehousePortalService
    {
        private readonly IWarehousePortalRepository _repository;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public WarehousePortalService(
            IWarehousePortalRepository repository,
            ICancellableUnitOfWork unitOfWork)
        {
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<PagedResponse<WarehouseItemResponseDto>>>
            GetItemsAsync(
                ClaimsPrincipal principal,
                WarehouseItemListQuery query,
                CancellationToken cancellationToken = default)
        {
            var warehouseIdResult = ResolveWarehouseId(principal);
            if (!warehouseIdResult.Succeeded)
                return ServiceResult<PagedResponse<WarehouseItemResponseDto>>.Failure(
                    warehouseIdResult.Message, warehouseIdResult.StatusCode);

            query ??= new WarehouseItemListQuery();
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);
            var rawSearch = string.IsNullOrWhiteSpace(query.Search)
                ? null
                : query.Search.Trim();
            var normalizedSearch = rawSearch is null
                ? null
                : ActiveIngredient.Normalize(rawSearch);

            var (items, totalCount) = await _repository.GetItemsPagedAsync(
                warehouseIdResult.Data, query.Status,
                normalizedSearch, rawSearch,
                pageNumber, pageSize, cancellationToken);

            return ServiceResult<PagedResponse<WarehouseItemResponseDto>>.Success(
                new PagedResponse<WarehouseItemResponseDto>
                {
                    Items = items.Select(ToDto).ToArray(),
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalCount = totalCount
                },
                "Warehouse items retrieved successfully.");
        }

        public async Task<ServiceResult<WarehouseItemResponseDto>> UpdateItemAsync(
            ClaimsPrincipal principal,
            Guid itemId,
            UpdateWarehouseItemDto request,
            CancellationToken cancellationToken = default)
        {
            var warehouseIdResult = ResolveWarehouseId(principal);
            if (!warehouseIdResult.Succeeded)
                return ServiceResult<WarehouseItemResponseDto>.Failure(
                    warehouseIdResult.Message, warehouseIdResult.StatusCode);

            if (request is null || request.ListPrice is null
                || request.DiscountPercentage is null
                || request.QuantityOnHand is null
                || request.IsAvailable is null)
                return ServiceResult<WarehouseItemResponseDto>.Failure(
                    "ListPrice, DiscountPercentage, QuantityOnHand and IsAvailable are required.",
                    400);

            if (request.ListPrice < 0 || request.QuantityOnHand < 0
                || request.DiscountPercentage < 0
                || request.DiscountPercentage > 100)
                return ServiceResult<WarehouseItemResponseDto>.Failure(
                    "Price and quantity cannot be negative, and discount must be between 0 and 100.",
                    400);

            var item = await _repository.GetItemByIdAsync(
                itemId, cancellationToken);

            // Another warehouse's item is reported as not found, so
            // inventory ids cannot be probed across warehouses.
            if (item is null || item.WarehouseId != warehouseIdResult.Data)
                return ServiceResult<WarehouseItemResponseDto>.Failure(
                    "Warehouse item was not found.", 404);

            if (item.Status == WarehouseItemStatus.DeletedFromSource)
                return ServiceResult<WarehouseItemResponseDto>.Failure(
                    "This item was deleted from the warehouse system and cannot be edited manually.",
                    409);

            item.UpdateManual(
                request.ListPrice.Value,
                request.DiscountPercentage.Value,
                request.QuantityOnHand.Value,
                request.IsAvailable.Value);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<WarehouseItemResponseDto>.Success(
                ToDto(item), "Warehouse item updated successfully.");
        }

        private static ServiceResult<Guid> ResolveWarehouseId(
            ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return ServiceResult<Guid>.Failure(
                    "Authentication is required.", 401);

            if (!principal.IsInRole(UserType.Warehouse.ToString()))
                return ServiceResult<Guid>.Failure(
                    "Only a warehouse account can access warehouse items.", 403);

            var claim = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(claim, out var warehouseId)
                || warehouseId == Guid.Empty)
                return ServiceResult<Guid>.Failure(
                    "The authenticated warehouse identity is invalid.", 401);

            return ServiceResult<Guid>.Success(warehouseId, string.Empty);
        }

        internal static WarehouseItemResponseDto ToDto(WarehouseItem item)
            => new()
            {
                Id = item.Id,
                WarehouseId = item.WarehouseId,
                Barcode = item.Barcode,
                NameAr = item.NameAr,
                NameEn = item.NameEn,
                Description = item.Description,
                UnitName = item.UnitName,
                QuantityOnHand = item.QuantityOnHand,
                ExpiryDate = item.ExpiryDate,
                ListPrice = item.ListPrice,
                DiscountPercentage = item.DiscountPercentage,
                NetPrice = item.GetNetUnitPrice(),
                Status = item.Status,
                IsAvailable = item.Status == WarehouseItemStatus.Active,
                LastSyncedAt = item.LastSyncedAt,
                SourceUpdatedAt = item.SourceUpdatedAt,
                CreatedAt = item.CreatedAt,
                UpdatedAt = item.UpdatedAt
            };
    }
}