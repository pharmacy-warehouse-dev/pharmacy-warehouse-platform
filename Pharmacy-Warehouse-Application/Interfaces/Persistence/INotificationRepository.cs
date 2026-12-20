
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.DTO.shared;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    public interface INotificationRepository
    {
        Task<UserDeviceToken?> GetDeviceTokenAsync(
            string token,
            CancellationToken cancellationToken = default);

        Task AddDeviceTokenAsync(
            UserDeviceToken deviceToken,
            CancellationToken cancellationToken = default);

        Task<PagedResponse<NotificationResponseDto>>
            GetForUserAsync(
                Guid userId,
                NotificationListQuery query,
                CancellationToken cancellationToken = default);

        Task<Notification?> GetByIdForUserAsync(
            Guid notificationId,
            Guid userId,
            CancellationToken cancellationToken = default);

        Task AddNotificationAsync(
            Notification notification,
            CancellationToken cancellationToken = default);
    }
}