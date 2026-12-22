
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{

    public interface IAdminWarehouseRepository
    {
        Task<bool> IsActiveSuperAdminAsync(Guid userId, CancellationToken cancellationToken = default);

        Task<PagedResponse<AdminWarehouseListItemDto>> GetAllAsync(
            AdminWarehouseListQuery query,
            CancellationToken cancellationToken = default);

        Task<AdminWarehouseDetailsDto?> GetDetailsByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<Warehouse?> GetByIdForUpdateAsync(
            Guid id,
            CancellationToken cancellationToken = default);
          Task AddServiceAreaAsync(
                WarehouseServiceArea serviceArea,
                CancellationToken cancellationToken = default);
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        Task<int> SaveChangesWithWhatsAppNotificationAsync(
            Notification notification,
            CancellationToken cancellationToken = default);
    }

}
