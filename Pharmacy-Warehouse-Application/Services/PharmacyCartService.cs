using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

// One cart per owner: the pharmacy admin works on the pharmacy cart
// (BranchId null) and may fully work on any of their branch carts
// by branch id; a branch employee only on their own branch cart.
// Items store the warehouse item reference and quantity only; prices
// are calculated live later, at distribute/check time.
public sealed class PharmacyCartService : IPharmacyCartService
{
    private readonly IPharmacyAccessService _pharmacyAccess;
    private readonly ICancellableRepository<Cart> _cartRepository;
    private readonly ICancellableRepository<CartItem> _cartItemRepository;
    private readonly ICancellableRepository<WarehouseItem> _warehouseItemRepository;
    private readonly ICancellableRepository<Warehouse> _warehouseRepository;
    private readonly ICancellableRepository<WarehouseServiceArea> _serviceAreaRepository;
    private readonly ICancellableRepository<PharmacyBranch> _branchRepository;
    private readonly ICoveringWarehouseService _coveringWarehouses;
    private readonly IPharmacySearchRepository _searchRepository;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public PharmacyCartService(IPharmacyAccessService pharmacyAccess, ICancellableRepository<Cart> cartRepository,
        ICancellableRepository<CartItem> cartItemRepository, ICancellableRepository<WarehouseItem> warehouseItemRepository,
        ICancellableRepository<Warehouse> warehouseRepository, ICancellableRepository<WarehouseServiceArea> serviceAreaRepository,
        ICancellableRepository<PharmacyBranch> branchRepository,
        ICoveringWarehouseService coveringWarehouses, IPharmacySearchRepository searchRepository,
        ICancellableUnitOfWork unitOfWork)
    {
        _pharmacyAccess = pharmacyAccess;
        _cartRepository = cartRepository;
        _cartItemRepository = cartItemRepository;
        _warehouseItemRepository = warehouseItemRepository;
        _warehouseRepository = warehouseRepository;
        _serviceAreaRepository = serviceAreaRepository;
        _branchRepository = branchRepository;
        _coveringWarehouses = coveringWarehouses;
        _searchRepository = searchRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<CartDto>> GetCartAsync(Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        var branchResult = await ResolveBranchAsync(access, branchId, cancellationToken);
        if (!branchResult.Succeeded)
            return Failure(branchResult);
        branchId = branchResult.Data!.BranchId;

        var cart = await FindCartAsync(access, branchId, cancellationToken);
        if (cart is null)
            return ServiceResult<CartDto>.Success(EmptyCart(access, branchId), "Cart retrieved successfully.");

        return ServiceResult<CartDto>.Success(await BuildCartDtoAsync(cart, cancellationToken), "Cart retrieved successfully.");
    }

    public async Task<ServiceResult<CartDto>> AddItemAsync(AddCartItemDto request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        if (request is null || request.WarehouseItemId == Guid.Empty)
            return ValidationFailure("warehouseItemId", "Warehouse item id is required.");

        if (request.Quantity < 1)
            return ValidationFailure("quantity", "Quantity must be at least 1.");

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        var branchResult = await ResolveBranchAsync(access, branchId, cancellationToken);
        if (!branchResult.Succeeded)
            return Failure(branchResult);
        branchId = branchResult.Data!.BranchId;
        var branch = branchResult.Data!.Branch;

        // A warehouse the pharmacy cannot order from is not revealed:
        // missing item, unavailable warehouse and non-covering warehouse
        // all answer 404. Only an item in a covering, orderable
        // warehouse can answer 409 for being inactive or expired.
        var warehouseItem = await _warehouseItemRepository.GetByIdAsync(request.WarehouseItemId, cancellationToken);
        if (warehouseItem is null)
            return ItemNotFoundFailure();

        var warehouse = await _warehouseRepository.GetByIdAsync(warehouseItem.WarehouseId, cancellationToken);
        if (warehouse is null || warehouse.ApprovalStatus != ApprovalState.Approved || !warehouse.IsActiveUser
            || !warehouse.IsActive || !warehouse.SearchVisible || !warehouse.CanReceiveOrders)
            return ItemNotFoundFailure();

        var location = branch?.LocationPin ?? access.Pharmacy.LocationPin;
        var serviceAreas = await _serviceAreaRepository.ToListAsync(
            _serviceAreaRepository.Query().Where(area => area.WarehouseId == warehouse.Id && area.IsActive), cancellationToken);
        if (!serviceAreas.Any(area => area.CoversLocation(location)))
            return ItemNotFoundFailure();

        if (warehouseItem.Status != WarehouseItemStatus.Active)
            return ServiceResult<CartDto>.Failure("Warehouse item is not available.", StatusCodes.Status409Conflict);

        if (warehouseItem.IsExpired(DateOnly.FromDateTime(DateTime.UtcNow)))
            return ServiceResult<CartDto>.Failure("Warehouse item is expired.", StatusCodes.Status409Conflict);

        try
        {
            var cart = await FindCartAsync(access, branchId, cancellationToken);
            var cartCreated = cart is null;
            if (cart is null)
            {
                cart = new Cart(access.Pharmacy.Id, branchId);
                await _cartRepository.AddAsync(cart, cancellationToken);
            }

            var existingItem = await _cartItemRepository.FirstOrDefaultAsync(
                item => item.CartId == cart.Id && item.WarehouseItemId == warehouseItem.Id, cancellationToken);
            if (existingItem is null)
                await _cartItemRepository.AddAsync(new CartItem(cart.Id, warehouseItem.Id, request.Quantity), cancellationToken);
            else
                existingItem.IncreaseQuantity(request.Quantity);

            cart.Touch();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var statusCode = cartCreated ? StatusCodes.Status201Created : StatusCodes.Status200OK;
            return ServiceResult<CartDto>.Success(await BuildCartDtoAsync(cart, cancellationToken), "Cart item added successfully.", statusCode);
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<CartDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (ConcurrencyConflictException)
        {
            return ConflictFailure();
        }
    }

    public async Task<ServiceResult<CartDto>> UpdateItemAsync(Guid itemId, UpdateCartItemDto request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        if (itemId == Guid.Empty)
            return ValidationFailure("id", "Cart item id is required.");

        if (request is null || request.Quantity < 1)
            return ValidationFailure("quantity", "Quantity must be at least 1.");

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        var branchResult = await ResolveBranchAsync(access, branchId, cancellationToken);
        if (!branchResult.Succeeded)
            return Failure(branchResult);
        branchId = branchResult.Data!.BranchId;

        var cart = await FindCartAsync(access, branchId, cancellationToken);
        var item = cart is null ? null : await FindOwnItemAsync(cart, itemId, cancellationToken);
        if (cart is null || item is null)
            return CartItemNotFoundFailure();

        try
        {
            item.SetQuantity(request.Quantity);
            cart.Touch();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<CartDto>.Success(await BuildCartDtoAsync(cart, cancellationToken), "Cart item updated successfully.");
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<CartDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (ConcurrencyConflictException)
        {
            return ConflictFailure();
        }
    }

    public async Task<ServiceResult<CartDto>> RemoveItemAsync(Guid itemId, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        if (itemId == Guid.Empty)
            return ValidationFailure("id", "Cart item id is required.");

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        var branchResult = await ResolveBranchAsync(access, branchId, cancellationToken);
        if (!branchResult.Succeeded)
            return Failure(branchResult);
        branchId = branchResult.Data!.BranchId;

        var cart = await FindCartAsync(access, branchId, cancellationToken);
        var item = cart is null ? null : await FindOwnItemAsync(cart, itemId, cancellationToken);
        if (cart is null || item is null)
            return CartItemNotFoundFailure();

        try
        {
            _cartItemRepository.Delete(item);
            cart.Touch();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<CartDto>.Success(await BuildCartDtoAsync(cart, cancellationToken), "Cart item removed successfully.");
        }
        catch (ConcurrencyConflictException)
        {
            return ConflictFailure();
        }
    }

    public async Task<ServiceResult<CartDto>> ClearCartAsync(Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        var branchResult = await ResolveBranchAsync(access, branchId, cancellationToken);
        if (!branchResult.Succeeded)
            return Failure(branchResult);
        branchId = branchResult.Data!.BranchId;

        var cart = await FindCartAsync(access, branchId, cancellationToken);
        if (cart is null)
            return ServiceResult<CartDto>.Success(EmptyCart(access, branchId), "Cart cleared successfully.");

        try
        {
            var items = await _cartItemRepository.ToListAsync(
                _cartItemRepository.Query().Where(item => item.CartId == cart.Id), cancellationToken);
            foreach (var item in items)
                _cartItemRepository.Delete(item);

            cart.Touch();
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult<CartDto>.Success(await BuildCartDtoAsync(cart, cancellationToken), "Cart cleared successfully.");
        }
        catch (ConcurrencyConflictException)
        {
            return ConflictFailure();
        }
    }

    public async Task<ServiceResult<CartCheckDto>> DistributeAsync(CartPaymentTermRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var contextResult = await ResolveCartContextAsync(request, branchId, cancellationToken);
        if (!contextResult.Succeeded)
            return ServiceResult<CartCheckDto>.Failure(contextResult.Message, contextResult.StatusCode, contextResult.Errors);

        var context = contextResult.Data!;
        if (context.Cart is null)
            return ServiceResult<CartCheckDto>.Success(EmptyCheck(context), "Cart is empty.");

        try
        {
            var items = await LoadCartItemsAsync(context.Cart, cancellationToken);
            if (items.Count == 0)
            {
                if (request?.PaymentTerm is not null && context.Cart.PaymentTerm != context.PaymentTerm)
                {
                    context.Cart.SetPaymentTerm(context.PaymentTerm);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }
                return ServiceResult<CartCheckDto>.Success(EmptyCheck(context), "Cart is empty.");
            }

            var warehouseItems = await LoadWarehouseItemsAsync(items, cancellationToken);
            var covering = await LoadCoveringAsync(context, cancellationToken);
            var eligible = EligibleCovering(covering, context.PaymentTerm);

            // Aggregate by barcode so duplicate lines for the same item
            // from different warehouses distribute as one quantity.
            var linesByBarcode = new Dictionary<string, List<CartItem>>();
            foreach (var item in items)
            {
                if (!warehouseItems.TryGetValue(item.WarehouseItemId, out var warehouseItem))
                    continue;
                if (!linesByBarcode.TryGetValue(warehouseItem.Barcode, out var lines))
                    linesByBarcode[warehouseItem.Barcode] = lines = [];
                lines.Add(item);
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            foreach (var (barcode, lines) in linesByBarcode)
            {
                var requested = lines.Sum(item => item.Quantity);
                var candidates = eligible.Count == 0
                    ? []
                    : (await _searchRepository.GetItemsByBarcodeAsync(eligible.Keys.ToArray(), barcode, cancellationToken))
                        .Where(candidate => candidate.Status == WarehouseItemStatus.Active
                            && !candidate.IsExpired(today)
                            && candidate.QuantityOnHand >= 1
                            && eligible[candidate.WarehouseId].Warehouse.CanReceiveOrders)
                        .Select(candidate => new
                        {
                            Item = candidate,
                            Covering = eligible[candidate.WarehouseId],
                            Discount = eligible[candidate.WarehouseId].Pricing!.GetDiscountPercentage(context.PaymentTerm)!.Value,
                            NetUnitPrice = NetUnitPrice(candidate.ListPrice, eligible[candidate.WarehouseId].Pricing!.GetDiscountPercentage(context.PaymentTerm)!.Value)
                        })
                        .OrderBy(candidate => candidate.NetUnitPrice)
                        .ThenByDescending(candidate => candidate.Discount)
                        .ThenBy(candidate => candidate.Covering.DistanceKm)
                        .ThenBy(candidate => candidate.Covering.Warehouse.Name)
                        .ThenBy(candidate => candidate.Item.Id)
                        .ToList();

                if (candidates.Count == 0)
                    continue;

                var allocations = new List<(WarehouseItem Item, int Quantity)>();
                var remaining = requested;
                foreach (var candidate in candidates)
                {
                    if (remaining == 0)
                        break;
                    var allocated = Math.Min(remaining, (int)Math.Floor(candidate.Item.QuantityOnHand));
                    if (allocated < 1)
                        continue;
                    allocations.Add((candidate.Item, allocated));
                    remaining -= allocated;
                }

                if (allocations.Count == 0)
                    continue;

                // Stock ran out: keep the remainder on the best
                // warehouse so check can flag the shortage instead of
                // silently dropping quantity.
                if (remaining > 0)
                {
                    var best = allocations[0];
                    allocations[0] = (best.Item, best.Quantity + remaining);
                }

                // Reuse a line that already points at the allocated
                // warehouse item instead of delete + insert, which
                // would clash on the unique cart/item index.
                var reusableLines = lines.ToDictionary(line => line.WarehouseItemId);
                foreach (var allocation in allocations)
                {
                    if (reusableLines.Remove(allocation.Item.Id, out var existingLine))
                        existingLine.SetQuantity(allocation.Quantity);
                    else
                        await _cartItemRepository.AddAsync(new CartItem(context.Cart.Id, allocation.Item.Id, allocation.Quantity), cancellationToken);
                }
                foreach (var line in reusableLines.Values)
                    _cartItemRepository.Delete(line);
            }

            context.Cart.SetPaymentTerm(context.PaymentTerm);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var check = await BuildCheckAsync(context, covering, cancellationToken);
            return ServiceResult<CartCheckDto>.Success(check, "Cart distributed successfully.");
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<CartCheckDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (ConcurrencyConflictException)
        {
            return CheckConflictFailure();
        }
    }

    public async Task<ServiceResult<CartCheckDto>> CheckAsync(CartPaymentTermRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var contextResult = await ResolveCartContextAsync(request, branchId, cancellationToken);
        if (!contextResult.Succeeded)
            return ServiceResult<CartCheckDto>.Failure(contextResult.Message, contextResult.StatusCode, contextResult.Errors);

        var context = contextResult.Data!;
        if (context.Cart is null)
            return ServiceResult<CartCheckDto>.Success(EmptyCheck(context), "Cart is empty.");

        try
        {
            if (request?.PaymentTerm is not null && context.Cart.PaymentTerm != context.PaymentTerm)
            {
                context.Cart.SetPaymentTerm(context.PaymentTerm);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            var covering = await LoadCoveringAsync(context, cancellationToken);
            var check = await BuildCheckAsync(context, covering, cancellationToken);
            return ServiceResult<CartCheckDto>.Success(check, check.Warehouses.Count == 0 && check.Issues.Count == 0 ? "Cart is empty." : "Cart checked successfully.");
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<CartCheckDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }
        catch (ConcurrencyConflictException)
        {
            return CheckConflictFailure();
        }
    }

    private sealed record CartContext(PharmacyAccessContext Access, Guid? BranchId, PharmacyBranch? Branch, Cart? Cart, PaymentTerm PaymentTerm);

    private sealed record BranchSelection(Guid? BranchId, PharmacyBranch? Branch);

    // A branch employee is pinned to their own branch; asking for any
    // other branch answers 404. The pharmacy admin may select one of
    // their own approved branches, or none for the pharmacy cart.
    private async Task<ServiceResult<BranchSelection>> ResolveBranchAsync(PharmacyAccessContext access, Guid? requestedBranchId, CancellationToken cancellationToken)
    {
        if (access.IsBranchEmployee)
        {
            if (access.Branch is null)
                return ServiceResult<BranchSelection>.Failure("Your branch must be active and approved to access this resource.", StatusCodes.Status403Forbidden);
            if (requestedBranchId is not null && requestedBranchId != access.Branch.Id)
                return ServiceResult<BranchSelection>.Failure("Branch was not found.", StatusCodes.Status404NotFound);
            return ServiceResult<BranchSelection>.Success(new BranchSelection(access.Branch.Id, access.Branch), string.Empty);
        }

        if (requestedBranchId is null)
            return ServiceResult<BranchSelection>.Success(new BranchSelection(null, null), string.Empty);

        var branch = await _branchRepository.GetByIdAsync(requestedBranchId.Value, cancellationToken);
        if (branch is null || branch.ParentPharmacyId != access.Pharmacy.Id)
            return ServiceResult<BranchSelection>.Failure("Branch was not found.", StatusCodes.Status404NotFound);
        if (branch.ApprovalStatus != ApprovalState.Approved || !branch.IsActive)
            return ServiceResult<BranchSelection>.Failure("Your branch must be active and approved to access this resource.", StatusCodes.Status403Forbidden);

        return ServiceResult<BranchSelection>.Success(new BranchSelection(branch.Id, branch), string.Empty);
    }

    private async Task<ServiceResult<CartContext>> ResolveCartContextAsync(CartPaymentTermRequestDto? request, Guid? requestedBranchId, CancellationToken cancellationToken)
    {
        if (request?.PaymentTerm is not PaymentTerm paymentTerm || !Enum.IsDefined(paymentTerm))
        {
            var errors = new Dictionary<string, string[]> { ["paymentTerm"] = ["Payment term is required and must be Cash, Credit15, Credit30, Credit45, or Credit60."] };
            return ServiceResult<CartContext>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return ServiceResult<CartContext>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);

        var access = accessResult.Data!;
        var branchResult = await ResolveBranchAsync(access, requestedBranchId, cancellationToken);
        if (!branchResult.Succeeded)
            return ServiceResult<CartContext>.Failure(branchResult.Message, branchResult.StatusCode, branchResult.Errors);

        var branch = branchResult.Data!;
        var cart = await FindCartAsync(access, branch.BranchId, cancellationToken);

        if (paymentTerm != PaymentTerm.Cash && !access.Pharmacy.CreditEligible)
            return ServiceResult<CartContext>.Failure("Credit offers are available only to eligible pharmacies.", StatusCodes.Status403Forbidden);

        return ServiceResult<CartContext>.Success(new CartContext(access, branch.BranchId, branch.Branch, cart, paymentTerm), string.Empty);
    }

    private Task<IReadOnlyList<CoveringWarehouse>> LoadCoveringAsync(CartContext context, CancellationToken cancellationToken)
    {
        var location = context.Branch?.LocationPin ?? context.Access.Pharmacy.LocationPin;
        return _coveringWarehouses.GetCoveringWarehousesAsync(location, cancellationToken);
    }

    // Warehouses that can price the term: pricing set, term offered,
    // and credit enabled on the warehouse for a credit term.
    private static Dictionary<Guid, CoveringWarehouse> EligibleCovering(IReadOnlyList<CoveringWarehouse> covering, PaymentTerm paymentTerm) =>
        covering
            .Where(x => x.Pricing is not null
                && x.Pricing.OffersTerm(paymentTerm)
                && (paymentTerm == PaymentTerm.Cash || x.Warehouse.CreditPurchaseEnabled))
            .ToDictionary(x => x.Warehouse.Id);

    private async Task<List<CartItem>> LoadCartItemsAsync(Cart cart, CancellationToken cancellationToken)
    {
        var query = _cartItemRepository.Query()
            .Where(item => item.CartId == cart.Id)
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id);
        return (await _cartItemRepository.ToListAsync(query, cancellationToken)).ToList();
    }

    private async Task<Dictionary<Guid, WarehouseItem>> LoadWarehouseItemsAsync(List<CartItem> items, CancellationToken cancellationToken)
    {
        var warehouseItemIds = items.Select(item => item.WarehouseItemId).Distinct().ToList();
        var warehouseItems = await _warehouseItemRepository.ToListAsync(
            _warehouseItemRepository.Query().Where(item => warehouseItemIds.Contains(item.Id)), cancellationToken);
        return warehouseItems.ToDictionary(item => item.Id);
    }

    private async Task<CartCheckDto> BuildCheckAsync(CartContext context, IReadOnlyList<CoveringWarehouse> covering, CancellationToken cancellationToken)
    {
        var cart = context.Cart!;
        var items = await LoadCartItemsAsync(cart, cancellationToken);
        if (items.Count == 0)
            return EmptyCheck(context);

        var warehouseItems = await LoadWarehouseItemsAsync(items, cancellationToken);
        var warehouseIds = warehouseItems.Values.Select(item => item.WarehouseId).Distinct().ToList();
        var warehouses = await _warehouseRepository.ToListAsync(
            _warehouseRepository.Query().Where(warehouse => warehouseIds.Contains(warehouse.Id)), cancellationToken);
        var warehousesById = warehouses.ToDictionary(warehouse => warehouse.Id);
        var coveringById = covering.ToDictionary(x => x.Warehouse.Id);
        var serviceAreas = await _serviceAreaRepository.ToListAsync(
            _serviceAreaRepository.Query().Where(area => warehouseIds.Contains(area.WarehouseId) && area.IsActive), cancellationToken);
        var location = context.Branch?.LocationPin ?? context.Access.Pharmacy.LocationPin;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var issues = new List<CartIssueDto>();
        var groups = new Dictionary<Guid, (Warehouse Warehouse, List<CartCheckedItemDto> Items)>();

        foreach (var item in items)
        {
            if (!warehouseItems.TryGetValue(item.WarehouseItemId, out var warehouseItem)
                || !warehousesById.TryGetValue(warehouseItem.WarehouseId, out var warehouse))
            {
                issues.Add(new CartIssueDto { CartItemId = item.Id, Code = "ItemNotFound", Message = "A cart item no longer exists in its warehouse." });
                continue;
            }

            var lineIssues = new List<string>();
            coveringById.TryGetValue(warehouse.Id, out var coveringWarehouse);
            if (coveringWarehouse is null)
            {
                if (warehouse.ApprovalStatus != ApprovalState.Approved || !warehouse.IsActiveUser || !warehouse.IsActive || !warehouse.SearchVisible)
                    lineIssues.Add("WarehouseNotVisible");
                else if (!serviceAreas.Any(area => area.WarehouseId == warehouse.Id && area.IsApprovedAndActive() && area.CoversLocation(location)))
                    lineIssues.Add("WarehouseNotCovering");
                else
                    lineIssues.Add("WarehouseOffline");
            }
            if (!warehouse.CanReceiveOrders)
                lineIssues.Add("WarehouseCannotReceiveOrders");
            if (warehouseItem.Status != WarehouseItemStatus.Active)
                lineIssues.Add("Inactive");
            if (warehouseItem.IsExpired(today))
                lineIssues.Add("Expired");
            if (warehouseItem.QuantityOnHand <= 0)
                lineIssues.Add("OutOfStock");
            else if (warehouseItem.QuantityOnHand < item.Quantity)
                lineIssues.Add("InsufficientStock");

            var discount = 0m;
            if (coveringWarehouse is not null)
            {
                if (coveringWarehouse.Pricing is null || !coveringWarehouse.Pricing.OffersTerm(context.PaymentTerm))
                    lineIssues.Add("PaymentTermNotOffered");
                else if (context.PaymentTerm != PaymentTerm.Cash && !warehouse.CreditPurchaseEnabled)
                    lineIssues.Add("CreditNotEnabled");
                else
                    discount = coveringWarehouse.Pricing.GetDiscountPercentage(context.PaymentTerm)!.Value;
            }

            var netUnitPrice = NetUnitPrice(warehouseItem.ListPrice, discount);
            var isAvailable = lineIssues.Count == 0;
            var checkedItem = new CartCheckedItemDto
            {
                Id = item.Id,
                WarehouseItemId = warehouseItem.Id,
                Barcode = warehouseItem.Barcode,
                NameAr = warehouseItem.NameAr,
                NameEn = warehouseItem.NameEn,
                Quantity = item.Quantity,
                AvailableQuantity = warehouseItem.QuantityOnHand,
                ListPrice = warehouseItem.ListPrice,
                DiscountPercentage = discount,
                NetUnitPrice = netUnitPrice,
                LineNetTotal = Math.Round(netUnitPrice * item.Quantity, 2),
                ExpiryDate = warehouseItem.ExpiryDate,
                IsAvailable = isAvailable,
                Issues = lineIssues
            };

            foreach (var code in lineIssues)
                issues.Add(new CartIssueDto { CartItemId = item.Id, WarehouseId = warehouse.Id, Code = code, Message = IssueMessage(code, warehouseItem) });

            if (!groups.TryGetValue(warehouse.Id, out var group))
                groups[warehouse.Id] = group = (warehouse, []);
            group.Items.Add(checkedItem);
        }

        var groupDtos = groups.Values
            .OrderBy(group => group.Warehouse.Name)
            .Select(group =>
            {
                var total = group.Items.Where(item => item.IsAvailable).Sum(item => item.LineNetTotal);
                var belowMinimum = Math.Max(0m, group.Warehouse.MinOrderAmount - total);
                var hasAvailableItem = group.Items.Any(item => item.IsAvailable);
                return new CartWarehouseGroupDto
                {
                    WarehouseId = group.Warehouse.Id,
                    WarehouseName = group.Warehouse.Name,
                    MinOrderAmount = group.Warehouse.MinOrderAmount,
                    TotalNetAmount = total,
                    MeetsMinimum = belowMinimum == 0,
                    AmountBelowMinimum = belowMinimum,
                    // No suggestion when nothing in the group can be
                    // ordered; the line issues already say why.
                    MinimumSuggestion = belowMinimum == 0 || !hasAvailableItem
                        ? null
                        : $"Raise quantities from this warehouse by at least {belowMinimum:0.00}, or remove this warehouse group.",
                    Items = group.Items
                };
            })
            .ToList();

        foreach (var group in groupDtos.Where(group => group.MinimumSuggestion is not null))
            issues.Add(new CartIssueDto { WarehouseId = group.WarehouseId, Code = "BelowMinimumOrder", Message = group.MinimumSuggestion! });

        return new CartCheckDto
        {
            Id = cart.Id,
            PharmacyId = cart.PharmacyId,
            BranchId = cart.BranchId,
            PaymentTerm = context.PaymentTerm,
            IsReady = issues.Count == 0,
            TotalNetAmount = groupDtos.Sum(group => group.TotalNetAmount),
            Warehouses = groupDtos,
            Issues = issues
        };
    }

    private static decimal NetUnitPrice(decimal listPrice, decimal discountPercentage) =>
        Math.Round(listPrice * (1 - discountPercentage / 100m), 2);

    private static string IssueMessage(string code, WarehouseItem item) => code switch
    {
        "WarehouseNotVisible" => "The warehouse is not approved, active, or visible to pharmacies.",
        "WarehouseNotCovering" => "The warehouse does not cover this location.",
        "WarehouseOffline" => "The warehouse is offline.",
        "WarehouseCannotReceiveOrders" => "The warehouse is not receiving orders.",
        "Inactive" => "The warehouse item is not available.",
        "Expired" => "The warehouse item is expired.",
        "OutOfStock" => "The warehouse item is out of stock.",
        "InsufficientStock" => $"Only {item.QuantityOnHand:0.##} is available in the warehouse.",
        "PaymentTermNotOffered" => "The warehouse does not offer this payment term.",
        "CreditNotEnabled" => "The warehouse does not enable credit purchases.",
        _ => "The cart item has an issue."
    };

    private static CartCheckDto EmptyCheck(CartContext context) =>
        new()
        {
            Id = context.Cart?.Id,
            PharmacyId = context.Access.Pharmacy.Id,
            BranchId = context.BranchId,
            PaymentTerm = context.PaymentTerm,
            IsReady = false,
            TotalNetAmount = 0,
            Warehouses = [],
            Issues = []
        };

    private static ServiceResult<CartCheckDto> CheckConflictFailure() =>
        ServiceResult<CartCheckDto>.Failure("The cart could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);


    private Task<Cart?> FindCartAsync(PharmacyAccessContext access, Guid? branchId, CancellationToken cancellationToken) =>
        _cartRepository.FirstOrDefaultAsync(cart => cart.PharmacyId == access.Pharmacy.Id && cart.BranchId == branchId, cancellationToken);

    private Task<CartItem?> FindOwnItemAsync(Cart cart, Guid itemId, CancellationToken cancellationToken) =>
        _cartItemRepository.FirstOrDefaultAsync(item => item.Id == itemId && item.CartId == cart.Id, cancellationToken);

    private async Task<CartDto> BuildCartDtoAsync(Cart cart, CancellationToken cancellationToken)
    {
        var itemsQuery = _cartItemRepository.Query()
            .Where(item => item.CartId == cart.Id)
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id);
        var items = await _cartItemRepository.ToListAsync(itemsQuery, cancellationToken);
        if (items.Count == 0)
            return MapCart(cart, []);

        var warehouseItemIds = items.Select(item => item.WarehouseItemId).Distinct().ToList();
        var warehouseItems = await _warehouseItemRepository.ToListAsync(
            _warehouseItemRepository.Query().Where(item => warehouseItemIds.Contains(item.Id)), cancellationToken);
        var warehouseItemsById = warehouseItems.ToDictionary(item => item.Id);

        var warehouseIds = warehouseItems.Select(item => item.WarehouseId).Distinct().ToList();
        var warehouses = await _warehouseRepository.ToListAsync(
            _warehouseRepository.Query().Where(warehouse => warehouseIds.Contains(warehouse.Id)), cancellationToken);
        var warehousesById = warehouses.ToDictionary(warehouse => warehouse.Id);

        var itemDtos = new List<CartItemDto>();
        foreach (var item in items)
        {
            if (!warehouseItemsById.TryGetValue(item.WarehouseItemId, out var warehouseItem)
                || !warehousesById.TryGetValue(warehouseItem.WarehouseId, out var warehouse))
                continue;

            itemDtos.Add(new CartItemDto
            {
                Id = item.Id,
                WarehouseItemId = warehouseItem.Id,
                WarehouseId = warehouse.Id,
                WarehouseName = warehouse.Name,
                Barcode = warehouseItem.Barcode,
                NameAr = warehouseItem.NameAr,
                NameEn = warehouseItem.NameEn,
                Quantity = item.Quantity,
                ListPrice = warehouseItem.ListPrice,
                ExpiryDate = warehouseItem.ExpiryDate
            });
        }

        return MapCart(cart, itemDtos);
    }

    private static CartDto MapCart(Cart cart, IReadOnlyList<CartItemDto> items) =>
        new()
        {
            Id = cart.Id,
            PharmacyId = cart.PharmacyId,
            BranchId = cart.BranchId,
            PaymentTerm = cart.PaymentTerm,
            Items = items
        };

    private static CartDto EmptyCart(PharmacyAccessContext access, Guid? branchId) =>
        new()
        {
            Id = null,
            PharmacyId = access.Pharmacy.Id,
            BranchId = branchId,
            PaymentTerm = PaymentTerm.Cash,
            Items = []
        };

    private static ServiceResult<CartDto> Failure<T>(ServiceResult<T> result) =>
        ServiceResult<CartDto>.Failure(result.Message, result.StatusCode, result.Errors);

    private static ServiceResult<CartDto> ValidationFailure(string field, string message)
    {
        var errors = new Dictionary<string, string[]> { [field] = [message] };
        return ServiceResult<CartDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
    }


    private static ServiceResult<CartDto> ItemNotFoundFailure() =>
        ServiceResult<CartDto>.Failure("Warehouse item was not found.", StatusCodes.Status404NotFound);

    private static ServiceResult<CartDto> CartItemNotFoundFailure() =>
        ServiceResult<CartDto>.Failure("Cart item was not found.", StatusCodes.Status404NotFound);

    private static ServiceResult<CartDto> ConflictFailure() =>
        ServiceResult<CartDto>.Failure("The cart could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
}
