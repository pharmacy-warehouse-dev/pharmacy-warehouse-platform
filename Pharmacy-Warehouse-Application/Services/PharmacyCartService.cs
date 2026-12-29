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
// (BranchId null), a branch employee only on their own branch cart.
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
    private readonly ICancellableUnitOfWork _unitOfWork;

    public PharmacyCartService(IPharmacyAccessService pharmacyAccess, ICancellableRepository<Cart> cartRepository,
        ICancellableRepository<CartItem> cartItemRepository, ICancellableRepository<WarehouseItem> warehouseItemRepository,
        ICancellableRepository<Warehouse> warehouseRepository, ICancellableRepository<WarehouseServiceArea> serviceAreaRepository,
        ICancellableUnitOfWork unitOfWork)
    {
        _pharmacyAccess = pharmacyAccess;
        _cartRepository = cartRepository;
        _cartItemRepository = cartItemRepository;
        _warehouseItemRepository = warehouseItemRepository;
        _warehouseRepository = warehouseRepository;
        _serviceAreaRepository = serviceAreaRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<CartDto>> GetCartAsync(CancellationToken cancellationToken = default)
    {
        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        if (!TryGetBranchId(access, out var branchId))
            return BranchRequiredFailure();

        var cart = await FindCartAsync(access, branchId, cancellationToken);
        if (cart is null)
            return ServiceResult<CartDto>.Success(EmptyCart(access, branchId), "Cart retrieved successfully.");

        return ServiceResult<CartDto>.Success(await BuildCartDtoAsync(cart, cancellationToken), "Cart retrieved successfully.");
    }

    public async Task<ServiceResult<CartDto>> AddItemAsync(AddCartItemDto request, CancellationToken cancellationToken = default)
    {
        if (request is null || request.WarehouseItemId == Guid.Empty)
            return ValidationFailure("warehouseItemId", "Warehouse item id is required.");

        if (request.Quantity < 1)
            return ValidationFailure("quantity", "Quantity must be at least 1.");

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        if (!TryGetBranchId(access, out var branchId))
            return BranchRequiredFailure();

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

        var location = access.Branch?.LocationPin ?? access.Pharmacy.LocationPin;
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

    public async Task<ServiceResult<CartDto>> UpdateItemAsync(Guid itemId, UpdateCartItemDto request, CancellationToken cancellationToken = default)
    {
        if (itemId == Guid.Empty)
            return ValidationFailure("id", "Cart item id is required.");

        if (request is null || request.Quantity < 1)
            return ValidationFailure("quantity", "Quantity must be at least 1.");

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        if (!TryGetBranchId(access, out var branchId))
            return BranchRequiredFailure();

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

    public async Task<ServiceResult<CartDto>> RemoveItemAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        if (itemId == Guid.Empty)
            return ValidationFailure("id", "Cart item id is required.");

        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        if (!TryGetBranchId(access, out var branchId))
            return BranchRequiredFailure();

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

    public async Task<ServiceResult<CartDto>> ClearCartAsync(CancellationToken cancellationToken = default)
    {
        var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, cancellationToken);
        if (!accessResult.Succeeded)
            return Failure(accessResult);

        var access = accessResult.Data!;
        if (!TryGetBranchId(access, out var branchId))
            return BranchRequiredFailure();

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

    // The admin owns the pharmacy cart; an employee owns only their
    // branch cart and never falls back to the pharmacy cart.
    private static bool TryGetBranchId(PharmacyAccessContext access, out Guid? branchId)
    {
        branchId = access.IsBranchEmployee ? access.Branch?.Id : null;
        return !access.IsBranchEmployee || branchId is not null;
    }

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

    private static ServiceResult<CartDto> BranchRequiredFailure() =>
        ServiceResult<CartDto>.Failure("Your branch must be active and approved to access this resource.", StatusCodes.Status403Forbidden);

    private static ServiceResult<CartDto> ItemNotFoundFailure() =>
        ServiceResult<CartDto>.Failure("Warehouse item was not found.", StatusCodes.Status404NotFound);

    private static ServiceResult<CartDto> CartItemNotFoundFailure() =>
        ServiceResult<CartDto>.Failure("Cart item was not found.", StatusCodes.Status404NotFound);

    private static ServiceResult<CartDto> ConflictFailure() =>
        ServiceResult<CartDto>.Failure("The cart could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
}
