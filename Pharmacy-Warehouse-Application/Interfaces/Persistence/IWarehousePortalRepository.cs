using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    // Database access for the warehouse portal and admin warehouse
    // control. Reads and staged writes only; the unit of work commits.
    public interface IWarehousePortalRepository
    {
        Task<(IReadOnlyList<WarehouseItem> Items, int TotalCount)> GetItemsPagedAsync(
            Guid warehouseId,
            WarehouseItemStatus? status,
            string? normalizedSearch,
            string? rawSearch,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

        // Tracked, for manual edit.
        Task<WarehouseItem?> GetItemByIdAsync(
            Guid itemId,
            CancellationToken cancellationToken = default);

        // Tracked warehouse account, for settings and service area.
        Task<Warehouse?> GetWarehouseByIdAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        // The warehouse's current service area: the active one when
        // present, otherwise the most recently created. Tracked.
        Task<WarehouseServiceArea?> GetCurrentServiceAreaAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        Task AddServiceAreaAsync(
            WarehouseServiceArea serviceArea,
            CancellationToken cancellationToken = default);

        Task AddAuditLogAsync(
            AdminAuditLog auditLog,
            CancellationToken cancellationToken = default);
    }
}
