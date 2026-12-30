
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.retunsdto;
using Pharmacy_Warehouse_Application.DTO.shared;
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
        private readonly ICancellableUnitOfWork _unitOfWork;

        public CommissionService(IReturnRepository returns, ICommissionRepository commissions,
            ICancellableUnitOfWork unitOfWork)
        {
            _returns = returns;
            _commissions = commissions;
            _unitOfWork = unitOfWork;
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
            // Backfill records for completed orders that have none yet
            // (for example orders completed before this feature shipped).
            // The order-completion flow should call
            // EnsureForCompletedOrderAsync directly once it exists.
            var missing = await _commissions.GetCompletedOrdersWithoutCommissionAsync(ct);
            if (missing.Count > 0)
            {
                await _unitOfWork.ExecuteInTransactionAsync(async token =>
                {
                    foreach (var order in missing)
                        await EnsureForCompletedOrderAsync(order.Id, token);
                    return true;
                }, commit => commit, ct);
            }

            var page = await _commissions.ListAsync(query, ct);
            var mapped = new PagedResponse<CommissionDto>
            {
                Items = page.Items.Select(c => new CommissionDto(c.Id, c.OrderId, c.Order.OrderNumber,
                    c.WarehouseId, c.Warehouse.Name, c.OrderAmount, c.DiscountAmount, c.ReturnAmount,
                    c.NetAmount, c.CommissionRateSnapshot, c.CommissionAmount, c.Status,
                    c.CreatedAt, c.UpdatedAt)).ToList(),
                PageNumber = page.PageNumber,
                PageSize = page.PageSize,
                TotalCount = page.TotalCount
            };
            return ServiceResult<PagedResponse<CommissionDto>>.Success(mapped, "Commission records retrieved.");
        }
    }
}
