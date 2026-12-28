using Pharmacy_Warehouse_Application.DTO.agentcateloguedtos;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    // Persistence for agent catalogue sync. The service owns the
    // business rules; this repository only reads and stages writes.
    // Nothing here saves: the unit of work commits the whole batch.
    public interface IAgentCatalogueRepository
    {
        Task<AgentWarehouseSyncContext?> GetWarehouseSyncContextAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        Task<SyncLog?> GetSyncLogByIdempotencyKeyAsync(
            Guid warehouseId,
            string idempotencyKey,
            CancellationToken cancellationToken = default);

        Task<SyncLog?> GetLastCatalogueSyncAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        // Tracked, because the service updates them in place.
        Task<IReadOnlyList<WarehouseItem>> GetWarehouseItemsAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        Task<(int Active, int Inactive, int Deleted)> GetItemCountsAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default);

        Task AddSyncLogAsync(SyncLog syncLog, CancellationToken cancellationToken = default);
        Task AddWarehouseItemAsync(WarehouseItem item, CancellationToken cancellationToken = default);
    }
}
