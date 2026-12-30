
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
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

    // Commission is charged on the warehouse only, on completed orders,
    // after discount and after approved returns:
    //   Net = OrderAmount - Discount - ApprovedReturns
    //   Commission = Net * snapshot rate
    // One record per order; approving a return recalculates that record.
    public sealed class CommissionService : ICommissionService
    {
        private readonly IReturnRepository _returns;
        private readonly ICommissionRepository _commissions;
        private readonly ICurrentUserService _currentUser;
        private readonly ICancellableRepository<Warehouse> _warehouses;

        public CommissionService(IReturnRepository returns, ICommissionRepository commissions,
            ICurrentUserService currentUser, ICancellableRepository<Warehouse> warehouses)
        {
            _returns = returns;
            _commissions = commissions;
            _currentUser = currentUser;
            _warehouses = warehouses;
        }

        public async Task EnsureForCompletedOrderAsync(Guid orderId, CancellationToken ct = default)
        {
            var order = await _returns.GetOrderForReturnAsync(orderId, ct);
            if (order is null || order.Status != OrderStatus.Completed)
                return;

            var approvedReturns = await _returns.GetApprovedReturnAmountAsync(orderId, ct);
            var existing = await _commissions.GetByOrderIdAsync(orderId, ct);
            if (existing is null)
            {
                await _commissions.AddAsync(new CommissionRecord(
                    order.Id, order.WarehouseId, order.Subtotal, order.DiscountTotal,
                    approvedReturns, order.Warehouse.CommissionPercentage), ct);
            }
            else
            {
                existing.Recalculate(order.Subtotal, order.DiscountTotal, approvedReturns);
            }
        }

        public async Task<ServiceResult<PagedResponse<CommissionDto>>> ListAsync(CommissionListQuery query, CancellationToken ct = default)
        {
            // Records are created when an order completes and
            // recalculated when a return is approved. Listing only
            // reads; it never writes.
            var page = await _commissions.ListAsync(query, ct);
            var mapped = new PagedResponse<CommissionDto>
            {
                Items = page.Items.Select(c => new CommissionDto
                {
                    Id = c.Id,
                    OrderId = c.OrderId,
                    OrderNumber = c.Order.OrderNumber,
                    WarehouseId = c.WarehouseId,
                    WarehouseName = c.Warehouse.Name,
                    OrderAmount = c.OrderAmount,
                    DiscountAmount = c.DiscountAmount,
                    ReturnAmount = c.ReturnAmount,
                    NetAmount = c.NetAmount,
                    CommissionRate = c.CommissionRateSnapshot,
                    CommissionAmount = c.CommissionAmount,
                    Status = c.Status,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt
                }).ToList(),
                PageNumber = page.PageNumber,
                PageSize = page.PageSize,
                TotalCount = page.TotalCount
            };
            return ServiceResult<PagedResponse<CommissionDto>>.Success(mapped, "Commission records retrieved.");
        }

        public async Task<ServiceResult<PagedResponse<CommissionDto>>> ListForWarehouseAsync(CommissionListQuery query, CancellationToken ct = default)
        {
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId || userId == Guid.Empty)
                return ServiceResult<PagedResponse<CommissionDto>>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);
            var warehouse = await _warehouses.GetByIdAsync(userId, ct);
            if (warehouse is null)
                return ServiceResult<PagedResponse<CommissionDto>>.Failure("Warehouse account was not found.", StatusCodes.Status403Forbidden);
            if (!warehouse.IsActive || warehouse.ApprovalStatus != pharmacy_warehouse_Domain.Enums.UserEnums.ApprovalState.Approved)
                return ServiceResult<PagedResponse<CommissionDto>>.Failure("Your warehouse must be active and approved to access this resource.", StatusCodes.Status403Forbidden);

            // Warehouse id always comes from the token, never the query.
            var ownQuery = new CommissionListQuery
            {
                WarehouseId = warehouse.Id,
                OrderId = query.OrderId,
                Status = query.Status,
                DateFrom = query.DateFrom,
                DateTo = query.DateTo,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            };
            return await ListAsync(ownQuery, ct);
        }

    }
}
