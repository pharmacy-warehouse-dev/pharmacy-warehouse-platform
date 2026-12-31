using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{

    public sealed class RatingService : IRatingService
    {
        private readonly IPharmacyAccessService _pharmacyAccess;
        private readonly ICurrentUserService _currentUser;
        private readonly ICancellableRepository<Warehouse> _warehouses;
        private readonly IRatingRepository _ratings;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public RatingService(IPharmacyAccessService pharmacyAccess, ICurrentUserService currentUser,
            ICancellableRepository<Warehouse> warehouses, IRatingRepository ratings,
            ICancellableUnitOfWork unitOfWork)
        {
            _pharmacyAccess = pharmacyAccess;
            _currentUser = currentUser;
            _warehouses = warehouses;
            _ratings = ratings;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<RatingDto>> CreateAsync(Guid orderId, CreateRatingDto dto, CancellationToken ct = default)
        {
            var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, ct);
            if (!accessResult.Succeeded)
                return ServiceResult<RatingDto>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);
            var access = accessResult.Data!;

            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var order = await _ratings.GetOrderAsync(orderId, token);
                if (order is null || order.PharmacyId != access.Pharmacy.Id ||
                    (access.IsBranchEmployee && order.BranchId != access.Branch!.Id))
                    return ServiceResult<RatingDto>.Failure("Order was not found.", 404);
                if (order.Status != OrderStatus.Completed)
                    return ServiceResult<RatingDto>.Failure(
                        $"Only completed orders can be rated. Order status is {order.Status}.", 409);
                if (await _ratings.ExistsForOrderAsync(order.Id, token))
                    return ServiceResult<RatingDto>.Failure("This order has already been rated.", 409);

                var rating = new WarehouseRating(order.Id, order.PharmacyId, order.BranchId,
                    order.WarehouseId, dto.DeliverySpeed, dto.QuantityAccuracy, dto.Price, dto.Comment);
                await _ratings.AddAsync(rating, token);
                await _unitOfWork.SaveChangesAsync(token);
                return ServiceResult<RatingDto>.Success(ToDto(rating, order), "Rating submitted.", 201);
            }, result => result.Succeeded, ct);
        }

        public async Task<ServiceResult<WarehouseRatingsDto>> ListForWarehouseAsync(RatingListQuery query, CancellationToken ct = default)
        {
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId || userId == Guid.Empty)
                return ServiceResult<WarehouseRatingsDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);
            var warehouse = await _warehouses.GetByIdAsync(userId, ct);
            if (warehouse is null)
                return ServiceResult<WarehouseRatingsDto>.Failure("Warehouse account was not found.", StatusCodes.Status403Forbidden);
            if (!warehouse.IsActive || warehouse.ApprovalStatus != pharmacy_warehouse_Domain.Enums.UserEnums.ApprovalState.Approved)
                return ServiceResult<WarehouseRatingsDto>.Failure("Your warehouse must be active and approved to access this resource.", StatusCodes.Status403Forbidden);

            var (page, total, avgDelivery, avgAccuracy, avgPrice) =
                await _ratings.ListForWarehouseAsync(warehouse.Id, query, ct);
            var overall = total == 0 ? 0m : Math.Round((avgDelivery + avgAccuracy + avgPrice) / 3m, 2);
            var mapped = new PagedResponse<RatingDto>
            {
                Items = page.Items.Select(r => ToDto(r)).ToList(),
                PageNumber = page.PageNumber,
                PageSize = page.PageSize,
                TotalCount = page.TotalCount
            };
            return ServiceResult<WarehouseRatingsDto>.Success(
                new WarehouseRatingsDto(total, avgDelivery, avgAccuracy, avgPrice, overall, mapped),
                "Ratings retrieved.");
        }

        internal static RatingDto ToDto(WarehouseRating r, Order? order = null) => new()
        {
            Id = r.Id,
            OrderId = r.OrderId,
            OrderNumber = (order ?? r.Order).OrderNumber,
            PharmacyId = r.PharmacyId,
            PharmacyName = r.Pharmacy?.Name ?? order?.Pharmacy.Name ?? string.Empty,
            DeliverySpeed = r.DeliverySpeed,
            QuantityAccuracy = r.QuantityAccuracy,
            Price = r.Price,
            AverageRating = r.AverageRating,
            Comment = r.Comment,
            CreatedAt = r.CreatedAt
        };
    }
}