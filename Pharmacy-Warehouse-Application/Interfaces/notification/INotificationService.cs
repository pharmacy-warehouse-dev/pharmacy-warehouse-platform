using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.DTO.shared;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.deviceplatform;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.notification
{
    public interface INotificationService
    {
        Task<ServiceResult<DeviceTokenResponseDto>> RegisterDeviceTokenAsync(
            string token,
            DevicePlatform platform,
            CancellationToken cancellationToken = default);
        Task<ServiceResult<PagedResponse<NotificationResponseDto>>>
            GetNotificationsAsync(
                NotificationListQuery query,
                CancellationToken cancellationToken = default);
        Task<ServiceResult<bool>> MarkAsReadAsync(Guid notificationId, CancellationToken cancellationToken = default);
        Task<Notification> CreateNotificationAsync(Guid userId, NotificationType type, string message, CancellationToken cancellationToken = default);
    }
}
