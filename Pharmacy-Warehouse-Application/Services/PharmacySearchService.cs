using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.pharmacy_searchdtos;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    // Pharmacy search over warehouse items (the warehouses' own
    // drugs). Platform Drugs are not searched here and a warehouse
    // item needs no relation to a platform Drug.
    public sealed class PharmacySearchService : IPharmacySearchService
    {
        private readonly IPharmacySearchRepository _repository;
        private readonly ICoveringWarehouseService _coveringWarehouses;

        public PharmacySearchService(
            IPharmacySearchRepository repository,
            ICoveringWarehouseService coveringWarehouses)
        {
            _repository = repository;
            _coveringWarehouses = coveringWarehouses;
        }

        public async Task<ServiceResult<PagedResponse<PharmacyOfferDto>>>
            SearchAsync(
                ClaimsPrincipal principal,
                PharmacySearchQuery query,
                CancellationToken cancellationToken = default)
        {
            var pharmacyResult = await ResolvePharmacyAsync(
                principal, cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<PagedResponse<PharmacyOfferDto>>.Failure(
                    pharmacyResult.Message, pharmacyResult.StatusCode);
            if (!IsValidPaymentTerm(query.PaymentTerm))
            {
                return ServiceResult<PagedResponse<PharmacyOfferDto>>.Failure(
                    "Invalid payment term.",
                    400,
                    new Dictionary<string, string[]>
                    {
                        ["paymentTerm"] = ["Payment term must be Cash, Credit15, Credit30, Credit45, or Credit60."]
                    });
            }
            query ??= new PharmacySearchQuery();

            var barcode = string.IsNullOrWhiteSpace(query.Barcode)
                ? null
                : query.Barcode.Trim();
            var searchText = string.IsNullOrWhiteSpace(query.Q)
                ? null
                : query.Q.Trim();

            if (searchText is null && barcode is null)
                return ServiceResult<PagedResponse<PharmacyOfferDto>>.Failure(
                    "Search text is required unless searching by barcode.",
                    400,
                    new Dictionary<string, string[]>
                    {
                        ["q"] = ["Search text is required unless searching by barcode."]
                    });

            var pharmacy = pharmacyResult.Data!;
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);

            // Credit offers appear only to an eligible pharmacy.
           // if (query.PaymentTerm != PaymentTerm.Cash
             //   && !pharmacy.IsCreditEligible)
            //{
              //  return ServiceResult<PagedResponse<PharmacyOfferDto>>.Success(
                //    EmptyPage(pageNumber, pageSize),
                  //  "Credit offers are available only to eligible pharmacies.");
            //}

            var covering = await _coveringWarehouses
                .GetCoveringWarehousesAsync(pharmacy, cancellationToken);

            var eligible = EligibleWarehouses(covering, query.PaymentTerm);

            var items = eligible.Count == 0
                ? Array.Empty<WarehouseItem>()
                : await _repository.SearchItemsAsync(
                    eligible.Keys.ToArray(),
                    searchText is null
                        ? null
                        : ActiveIngredient.Normalize(searchText),
                    barcode,
                    cancellationToken);

            var offers = items
                .Select(item => ToOffer(
                    item, eligible[item.WarehouseId], query.PaymentTerm))
                .ToList();

            offers = Order(offers, query.Ordering);

            var page = offers
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToArray();

            return ServiceResult<PagedResponse<PharmacyOfferDto>>.Success(
                new PagedResponse<PharmacyOfferDto>
                {
                    Items = page,
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalCount = offers.Count
                },
                "Search results retrieved successfully.");
        }

        public async Task<ServiceResult<IReadOnlyList<PharmacyOfferDto>>>
            GetOffersAsync(
                ClaimsPrincipal principal,
                Guid warehouseItemId,
                PaymentTerm paymentTerm,
                CancellationToken cancellationToken = default)
        {
            var pharmacyResult = await ResolvePharmacyAsync(
                principal, cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<IReadOnlyList<PharmacyOfferDto>>.Failure(
                    pharmacyResult.Message, pharmacyResult.StatusCode);

            var item = await _repository.GetItemByIdAsync(
                warehouseItemId, cancellationToken);
            if (item is null)
                return ServiceResult<IReadOnlyList<PharmacyOfferDto>>.Failure(
                    "Warehouse item was not found.", 404);
            if (!IsValidPaymentTerm(paymentTerm))
            {
                return ServiceResult<IReadOnlyList<PharmacyOfferDto>>.Failure(
                    "Invalid payment term.",
                    400,
                    new Dictionary<string, string[]>
                    {
                        ["paymentTerm"] = ["Payment term must be Cash, Credit15, Credit30, Credit45, or Credit60."]
                    });
            }
            var pharmacy = pharmacyResult.Data!;

            //if (paymentTerm != PaymentTerm.Cash && !pharmacy.IsCreditEligible)
              //  return ServiceResult<IReadOnlyList<PharmacyOfferDto>>.Success(
                //    Array.Empty<PharmacyOfferDto>(),
                  //  "Credit offers are available only to eligible pharmacies.");

            var covering = await _coveringWarehouses
                .GetCoveringWarehousesAsync(pharmacy, cancellationToken);

            var eligible = EligibleWarehouses(covering, paymentTerm);

            // Same item in other warehouses is matched by barcode,
            // the warehouse-owned identity of the item.
            var items = eligible.Count == 0
                ? Array.Empty<WarehouseItem>()
                : await _repository.GetItemsByBarcodeAsync(
                    eligible.Keys.ToArray(), item.Barcode, cancellationToken);

            var offers = items
                .Select(x => ToOffer(x, eligible[x.WarehouseId], paymentTerm))
                .ToList();

            // Distribution order: highest discount, then lowest
            // price, then nearest warehouse.
            offers = offers
                .OrderByDescending(x => x.DiscountPercentage)
                .ThenBy(x => x.NetPrice)
                .ThenBy(x => x.DistanceKm)
                .ToList();

            return ServiceResult<IReadOnlyList<PharmacyOfferDto>>.Success(
                offers, "Offers retrieved successfully.");
        }

        // Warehouses that can price the requested term: pricing must
        // be set, and a credit term must be enabled on the warehouse
        // and offered in its pricing.
        private static Dictionary<Guid, CoveringWarehouse> EligibleWarehouses(
            IReadOnlyList<CoveringWarehouse> covering,
            PaymentTerm paymentTerm)
            => covering
                .Where(x => x.Pricing is not null
                    && x.Pricing.OffersTerm(paymentTerm)
                    && (paymentTerm == PaymentTerm.Cash
                        || x.Warehouse.CreditPurchaseEnabled))
                .ToDictionary(x => x.Warehouse.Id);

        private static List<PharmacyOfferDto> Order(
            List<PharmacyOfferDto> offers,
            PharmacySearchOrdering ordering)
            => ordering switch
            {
                PharmacySearchOrdering.LowestPrice => offers
                    .OrderBy(x => x.NetPrice)
                    .ThenByDescending(x => x.DiscountPercentage)
                    .ThenBy(x => x.DistanceKm)
                    .ToList(),
                PharmacySearchOrdering.Nearest => offers
                    .OrderBy(x => x.DistanceKm)
                    .ThenByDescending(x => x.DiscountPercentage)
                    .ThenBy(x => x.NetPrice)
                    .ToList(),
                _ => offers
                    .OrderByDescending(x => x.DiscountPercentage)
                    .ThenBy(x => x.NetPrice)
                    .ThenBy(x => x.DistanceKm)
                    .ToList()
            };

        private static PharmacyOfferDto ToOffer(
            WarehouseItem item,
            CoveringWarehouse covering,
            PaymentTerm paymentTerm)
        {
            var termDiscount = covering.Pricing!
                .GetDiscountPercentage(paymentTerm)!.Value;

            // Effective discount: item discount plus the warehouse
            // payment-term discount, capped at 100%.
            var effectiveDiscount = Math.Min(
                100m, item.DiscountPercentage + termDiscount);

            var netPrice = Math.Round(
                item.ListPrice * (1 - effectiveDiscount / 100m), 2);

            return new PharmacyOfferDto
            {
                WarehouseItemId = item.Id,
                Barcode = item.Barcode,
                NameAr = item.NameAr,
                NameEn = item.NameEn,
                UnitName = item.UnitName,
                WarehouseId = covering.Warehouse.Id,
                WarehouseName = covering.Warehouse.Name,
                DistanceKm = Math.Round(covering.DistanceKm, 2),
                PaymentTerm = paymentTerm,
                ListPrice = item.ListPrice,
                DiscountPercentage = effectiveDiscount,
                ItemDiscountPercentage = item.DiscountPercentage,
                PaymentTermDiscountPercentage = termDiscount,
                NetPrice = netPrice,
                AvailableQuantity = item.QuantityOnHand,
                ExpiryDate = item.ExpiryDate
            };
        }

        private async Task<ServiceResult<Pharmacy>> ResolvePharmacyAsync(
            ClaimsPrincipal principal,
            CancellationToken cancellationToken)
        {
            if (principal.Identity?.IsAuthenticated != true)
                return ServiceResult<Pharmacy>.Failure(
                    "Authentication is required.", 401);

            if (!principal.IsInRole(UserType.Pharmacy.ToString()))
                return ServiceResult<Pharmacy>.Failure(
                    "Only a pharmacy account can search warehouse offers.",
                    403);

            var claim = principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(claim, out var pharmacyId)
                || pharmacyId == Guid.Empty)
                return ServiceResult<Pharmacy>.Failure(
                    "The authenticated pharmacy identity is invalid.", 401);

            var pharmacy = await _repository.GetPharmacyByIdAsync(
                pharmacyId, cancellationToken);

            if (pharmacy is null)
                return ServiceResult<Pharmacy>.Failure(
                    "Pharmacy was not found.", 404);

            if (!pharmacy.CanOperate())
                return ServiceResult<Pharmacy>.Failure(
                    "Pharmacy account is not approved or not active.", 403);

            return ServiceResult<Pharmacy>.Success(pharmacy, string.Empty);
        }
        private static bool IsValidPaymentTerm(PaymentTerm paymentTerm)
    => Enum.IsDefined(typeof(PaymentTerm), paymentTerm);
        private static PagedResponse<PharmacyOfferDto> EmptyPage(
            int pageNumber, int pageSize)
            => new()
            {
                Items = Array.Empty<PharmacyOfferDto>(),
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = 0
            };
    }
}
