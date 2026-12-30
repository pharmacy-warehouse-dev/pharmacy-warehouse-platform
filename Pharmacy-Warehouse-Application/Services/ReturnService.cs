using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.returns;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.returnenum;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{

    // Business logic for returns. Controllers bind/validate, the
    // repository reads/stages, this service owns every rule and commits
    // through the unit of work.
    public sealed class ReturnService : IReturnService
    {
        private readonly IPharmacyAccessService _pharmacyAccess;
        private readonly ICurrentUserService _currentUser;
        private readonly ICancellableRepository<Warehouse> _warehouses;
        private readonly IReturnRepository _returns;
        private readonly ICommissionService _commission;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public ReturnService(IPharmacyAccessService pharmacyAccess, ICurrentUserService currentUser,
            ICancellableRepository<Warehouse> warehouses, IReturnRepository returns,
            ICommissionService commission, ICancellableUnitOfWork unitOfWork)
        {
            _pharmacyAccess = pharmacyAccess;
            _currentUser = currentUser;
            _warehouses = warehouses;
            _returns = returns;
            _commission = commission;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<ReturnDto>> CreateAsync(Guid orderId, CreateReturnRequestDto dto, CancellationToken ct = default)
        {
            var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: true, ct);
            if (!accessResult.Succeeded)
                return ServiceResult<ReturnDto>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);
            var access = accessResult.Data!;

            if (dto.Items.GroupBy(i => i.OrderItemId).Any(g => g.Count() > 1))
                return Fail("Each order item can appear only once in a return request.", 400);

            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var order = await _returns.GetOrderForReturnAsync(orderId, token);
                if (order is null || order.PharmacyId != access.Pharmacy.Id ||
                    (access.IsBranchEmployee && order.BranchId != access.Branch!.Id))
                    return Fail("Order was not found.", 404);

                if (order.Status != OrderStatus.Completed)
                    return Fail($"Returns are only allowed on completed orders. Order status is {order.Status}.", 409);

                var reserved = await _returns.GetReservedReturnQuantitiesAsync(order.Id, token);
                var request = new ReturnRequest(order.Id, order.PharmacyId, order.BranchId, order.WarehouseId, dto.Reason);

                foreach (var line in dto.Items)
                {
                    var orderItem = order.Items.FirstOrDefault(i => i.Id == line.OrderItemId);
                    if (orderItem is null)
                        return Fail($"Order item {line.OrderItemId} does not belong to this order.", 400);

                    var alreadyReturned = reserved.GetValueOrDefault(orderItem.Id);
                    var available = orderItem.Quantity - alreadyReturned;
                    if (line.Quantity > available)
                        return Fail(
                            $"Cannot return {line.Quantity} of {orderItem.NameArSnapshot}: received {orderItem.Quantity}, " +
                            $"already in previous returns {alreadyReturned}, available {available}.", 409);

                    // Return value uses the net unit price after discount.
                    request.AddItem(new ReturnRequestItem(request.Id, orderItem.Id, line.Quantity, orderItem.NetUnitPrice));
                }

                await _returns.AddAsync(request, token);
                await _returns.AddNotificationAsync(Notification.CreateNotification(
                    order.WarehouseId, NotificationType.InApp,
                    $"New return request for order {order.OrderNumber}. Please respond within 48 hours."), token);

                await _unitOfWork.SaveChangesAsync(token);

                return ServiceResult<ReturnDto>.Success(ToDto(request, order), "Return request created.", 201);
            }, result => result.Succeeded, ct);
        }

        public async Task<ServiceResult<PagedResponse<ReturnDto>>> ListForPharmacyAsync(ReturnListQuery query, CancellationToken ct = default)
        {
            var accessResult = await _pharmacyAccess.GetCurrentAsync(requireOperating: false, ct);
            if (!accessResult.Succeeded)
                return ServiceResult<PagedResponse<ReturnDto>>.Failure(accessResult.Message, accessResult.StatusCode, accessResult.Errors);
            var access = accessResult.Data!;
            var branchId = access.IsBranchEmployee ? access.Branch!.Id : (Guid?)null;

            var page = await _returns.ListAsync(access.Pharmacy.Id, branchId, null, query, ct);
            return ServiceResult<PagedResponse<ReturnDto>>.Success(MapPage(page), "Returns retrieved.");
        }

        public async Task<ServiceResult<PagedResponse<ReturnDto>>> ListForWarehouseAsync(ReturnListQuery query, CancellationToken ct = default)
        {
            var warehouseResult = await GetCurrentWarehouseAsync(ct);
            if (!warehouseResult.Succeeded)
                return ServiceResult<PagedResponse<ReturnDto>>.Failure(warehouseResult.Message, warehouseResult.StatusCode);
            var page = await _returns.ListAsync(null, null, warehouseResult.Data!.Id, query, ct);
            return ServiceResult<PagedResponse<ReturnDto>>.Success(MapPage(page), "Returns retrieved.");
        }

        public async Task<ServiceResult<ReturnDto>> ApproveAsync(Guid returnId, CancellationToken ct = default)
        {
            var warehouseResult = await GetCurrentWarehouseAsync(ct);
            if (!warehouseResult.Succeeded)
                return ServiceResult<ReturnDto>.Failure(warehouseResult.Message, warehouseResult.StatusCode);
            var warehouse = warehouseResult.Data!;

            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var request = await _returns.GetByIdAsync(returnId, token);
                if (request is null || request.WarehouseId != warehouse.Id)
                    return Fail("Return request was not found.", 404);
                if (request.Status != ReturnStatus.Pending)
                    return Fail($"Return cannot be approved from {request.Status} status.", 409);

                request.Approve(warehouse.Id);

                // Flush first so the approved total below includes this
                // return, then recalculate the single commission record.
                await _unitOfWork.SaveChangesAsync(token);
                await _commission.EnsureForCompletedOrderAsync(request.OrderId, token);

                await _returns.AddNotificationAsync(Notification.CreateNotification(
                    request.PharmacyId, NotificationType.InApp,
                    $"Your return request for order {request.Order.OrderNumber} was approved."), token);

                await _unitOfWork.SaveChangesAsync(token);

                return ServiceResult<ReturnDto>.Success(ToDto(request), "Return approved.");
            }, result => result.Succeeded, ct);
        }

        public async Task<ServiceResult<ReturnDto>> RejectAsync(Guid returnId, RejectReturnDto dto, CancellationToken ct = default)
        {
            var warehouseResult = await GetCurrentWarehouseAsync(ct);
            if (!warehouseResult.Succeeded)
                return ServiceResult<ReturnDto>.Failure(warehouseResult.Message, warehouseResult.StatusCode);
            var warehouse = warehouseResult.Data!;

            return await _unitOfWork.ExecuteInTransactionAsync(async token =>
            {
                var request = await _returns.GetByIdAsync(returnId, token);
                if (request is null || request.WarehouseId != warehouse.Id)
                    return Fail("Return request was not found.", 404);
                if (request.Status != ReturnStatus.Pending)
                    return Fail($"Return cannot be rejected from {request.Status} status.", 409);

                request.Reject(warehouse.Id, dto.Reason);
                await _returns.AddNotificationAsync(Notification.CreateNotification(
                    request.PharmacyId, NotificationType.InApp,
                    $"Your return request for order {request.Order.OrderNumber} was rejected: {dto.Reason}"), token);

                await _unitOfWork.SaveChangesAsync(token);

                return ServiceResult<ReturnDto>.Success(ToDto(request), "Return rejected.");
            }, result => result.Succeeded, ct);
        }

        private async Task<ServiceResult<Warehouse>> GetCurrentWarehouseAsync(CancellationToken ct)
        {
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId || userId == Guid.Empty)
                return ServiceResult<Warehouse>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);
            
            var warehouse = await _warehouses.GetByIdAsync(userId, ct);
            if (warehouse is null)
                return ServiceResult<Warehouse>.Failure("Warehouse account was not found.", StatusCodes.Status403Forbidden);
            if (!warehouse.IsActive || warehouse.ApprovalStatus != ApprovalState.Approved)
                return ServiceResult<Warehouse>.Failure("Your warehouse must be active and approved to access this resource.", StatusCodes.Status403Forbidden);
            return ServiceResult<Warehouse>.Success(warehouse, "Warehouse resolved.");
        }

        private static ServiceResult<ReturnDto> Fail(string message, int status)
            => ServiceResult<ReturnDto>.Failure(message, status);

        private static PagedResponse<ReturnDto> MapPage(PagedResponse<ReturnRequest> page) => new()
        {
            Items = page.Items.Select(r => ToDto(r)).ToList(),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        };

        private static ReturnDto ToDto(ReturnRequest r, Order? order = null) => new()
        {
            Id = r.Id,
            OrderId = r.OrderId,
            OrderNumber = (order ?? r.Order).OrderNumber,
            PharmacyId = r.PharmacyId,
            PharmacyName = r.Pharmacy?.Name ?? order?.Pharmacy.Name ?? string.Empty,
            BranchId = r.BranchId,
            WarehouseId = r.WarehouseId,
            WarehouseName = r.Warehouse?.Name ?? order?.Warehouse.Name ?? string.Empty,
            Reason = r.Reason,
            Status = r.Status,
            ReturnAmount = r.TotalAmount,
            ResponseDueAt = r.ResponseDueAt,
            RespondedAt = r.RespondedAt,
            RejectionReason = r.RejectionReason,
            CreatedAt = r.CreatedAt,
            IsOverdue = r.Status == ReturnStatus.Pending && r.ResponseDueAt < DateTime.UtcNow,
            Items = r.Items.Select(i =>
            {
                var snapshot = i.OrderItem ?? order?.Items.FirstOrDefault(o => o.Id == i.OrderItemId);
                return new ReturnItemDto(i.Id, i.OrderItemId,
                    snapshot?.BarcodeSnapshot ?? string.Empty,
                    snapshot?.NameArSnapshot ?? string.Empty,
                    snapshot?.NameEnSnapshot, i.Quantity, i.UnitPrice, i.LineTotal);
            }).ToList()
        };
    }
}