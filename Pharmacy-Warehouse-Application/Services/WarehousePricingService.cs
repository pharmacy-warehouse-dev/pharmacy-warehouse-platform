
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.warehouspricing;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.warehouse;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{ // The warehouse's own pricing tiers. Identity from the JWT claim.
    public sealed class WarehousePricingService : IWarehousePricingService
    {
        private readonly IWarehousePricingRepository _repository;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public WarehousePricingService(
            IWarehousePricingRepository repository,
            ICancellableUnitOfWork unitOfWork)
        {
            _repository = repository;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<WarehousePricingDto>> GetPricingAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken = default)
        {
            var warehouseIdResult = ResolveWarehouseId(principal);
            if (!warehouseIdResult.Succeeded)
                return ServiceResult<WarehousePricingDto>.Failure(
                    warehouseIdResult.Message, warehouseIdResult.StatusCode);

            var pricing = await _repository.GetPricingByWarehouseIdAsync(
                warehouseIdResult.Data, cancellationToken);

            if (pricing is null)
                return ServiceResult<WarehousePricingDto>.Failure(
                    "Pricing tiers are not set for this warehouse yet.", 404);

            return ServiceResult<WarehousePricingDto>.Success(
                ToDto(pricing), "Pricing tiers retrieved successfully.");
        }

        public async Task<ServiceResult<WarehousePricingDto>> UpdatePricingAsync(
            ClaimsPrincipal principal,
            UpdateWarehousePricingDto request,
            CancellationToken cancellationToken = default)
        {
            var warehouseIdResult = ResolveWarehouseId(principal);
            if (!warehouseIdResult.Succeeded)
                return ServiceResult<WarehousePricingDto>.Failure(
                    warehouseIdResult.Message, warehouseIdResult.StatusCode);

            if (request is null || request.CashTier is < 1 or > 12)
                return ServiceResult<WarehousePricingDto>.Failure(
                    "Cash tier must be between 1 and 12.", 400);

            var warehouseId = warehouseIdResult.Data;
            var pricing = await _repository.GetPricingByWarehouseIdAsync(
                warehouseId, cancellationToken);

            var created = pricing is null;

            if (created)
            {
                pricing = WarehousePricing.Create(
                    warehouseId,
                    request.CashTier,
                    request.Credit15DiscountPercentage,
                    request.Credit30DiscountPercentage,
                    request.Credit45DiscountPercentage,
                    request.Credit60DiscountPercentage);

                await _repository.AddPricingAsync(pricing, cancellationToken);
            }
            else
            {
                pricing!.Update(
                    request.CashTier,
                    request.Credit15DiscountPercentage,
                    request.Credit30DiscountPercentage,
                    request.Credit45DiscountPercentage,
                    request.Credit60DiscountPercentage);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<WarehousePricingDto>.Success(
                ToDto(pricing),
                created
                    ? "Pricing tiers created successfully."
                    : "Pricing tiers updated successfully.",
                statusCode: created ? 201 : 200);
        }

        private static ServiceResult<Guid> ResolveWarehouseId(
            ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return ServiceResult<Guid>.Failure(
                    "Authentication is required.", 401);

            if (!principal.IsInRole(UserType.Warehouse.ToString()))
                return ServiceResult<Guid>.Failure(
                    "Only a warehouse account can manage pricing tiers.", 403);

            var claim = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(claim, out var warehouseId)
                || warehouseId == Guid.Empty)
                return ServiceResult<Guid>.Failure(
                    "The authenticated warehouse identity is invalid.", 401);

            return ServiceResult<Guid>.Success(warehouseId, string.Empty);
        }

        internal static WarehousePricingDto ToDto(WarehousePricing pricing)
            => new()
            {
                WarehouseId = pricing.WarehouseId,
                CashTier = pricing.CashTier,
                CashDiscountPercentage = pricing.CashDiscountPercentage,
                Credit15DiscountPercentage = pricing.Credit15DiscountPercentage,
                Credit30DiscountPercentage = pricing.Credit30DiscountPercentage,
                Credit45DiscountPercentage = pricing.Credit45DiscountPercentage,
                Credit60DiscountPercentage = pricing.Credit60DiscountPercentage
            };
    }
}
