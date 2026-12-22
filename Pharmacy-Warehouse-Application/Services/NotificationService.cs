using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.notification;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.deviceplatform;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    public sealed class NotificationService
       : INotificationService
    {
        private readonly INotificationRepository _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public NotificationService(
            INotificationRepository repository,
            ICurrentUserService currentUser,
            ICancellableUnitOfWork unitOfWork)
        {
            _repository = repository;
            _currentUser = currentUser;
            _unitOfWork = unitOfWork;
        }

        public async Task<
            ServiceResult<DeviceTokenResponseDto>>
            RegisterDeviceTokenAsync(
                string token,
                DevicePlatform platform,
                CancellationToken cancellationToken = default)
        {
            if (!_currentUser.UserId.HasValue)
            {
                return ServiceResult<DeviceTokenResponseDto>.Failure(
                    "User is not authenticated.",
                    StatusCodes.Status401Unauthorized);
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                return ServiceResult<DeviceTokenResponseDto>.Failure(
                    "Device token is required.",
                    StatusCodes.Status400BadRequest);
            }

            if (!Enum.IsDefined(
                    typeof(DevicePlatform),
                    platform))
            {
                return ServiceResult<DeviceTokenResponseDto>.Failure(
                    "Device platform is invalid.",
                    StatusCodes.Status400BadRequest);
            }

            var normalizedToken = token.Trim();
            var now = DateTime.UtcNow;

            var deviceToken =
                await _repository.GetDeviceTokenAsync(
                    normalizedToken,
                    cancellationToken);

            if (deviceToken is null)
            {
                deviceToken = UserDeviceToken.Create(
                    _currentUser.UserId.Value,
                    normalizedToken,
                    platform,
                    now);

                await _repository.AddDeviceTokenAsync(
                    deviceToken,
                    cancellationToken);
            }
            else
            {
                deviceToken.Update(
                    platform,
                    now);
            }

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            return ServiceResult<DeviceTokenResponseDto>.Success(
                new DeviceTokenResponseDto
                {
                    Id = deviceToken.Id,
                    Token = deviceToken.Token,
                    Platform = deviceToken.Platform,
                    IsActive = deviceToken.IsActive,
                    LastUsedAt = deviceToken.LastUsedAt
                },
                "Device token registered successfully.");
        }

        public async Task<
            ServiceResult<PagedResponse<NotificationResponseDto>>>
            GetNotificationsAsync(
                NotificationListQuery query,
                CancellationToken cancellationToken = default)
        {
            if (!_currentUser.UserId.HasValue)
            {
                return ServiceResult<
                    PagedResponse<NotificationResponseDto>>.Failure(
                        "User is not authenticated.",
                        StatusCodes.Status401Unauthorized);
            }
            if (query.ReadAtFrom.HasValue &&
    query.ReadAtTo.HasValue &&
    query.ReadAtFrom > query.ReadAtTo)
            {
                return ServiceResult<
                    PagedResponse<NotificationResponseDto>>.Failure(
                        "ReadAtFrom must be less than or equal to ReadAtTo.",
                        StatusCodes.Status400BadRequest);
            }

            if (query.SentAtFrom.HasValue &&
                query.SentAtTo.HasValue &&
                query.SentAtFrom > query.SentAtTo)
            {
                return ServiceResult<
                    PagedResponse<NotificationResponseDto>>.Failure(
                        "SentAtFrom must be less than or equal to SentAtTo.",
                        StatusCodes.Status400BadRequest);
            }

            if (query.CreatedAtFrom.HasValue &&
                query.CreatedAtTo.HasValue &&
                query.CreatedAtFrom > query.CreatedAtTo)
            {
                return ServiceResult<
                    PagedResponse<NotificationResponseDto>>.Failure(
                        "CreatedAtFrom must be less than or equal to CreatedAtTo.",
                        StatusCodes.Status400BadRequest);
            }
            var result =
                await _repository.GetForUserAsync(
                    _currentUser.UserId.Value,
                    query,
                    cancellationToken);

            return ServiceResult<
                PagedResponse<NotificationResponseDto>>.Success(
                    result,
                    "Notifications retrieved successfully.");
        }

        public async Task<ServiceResult<bool>>
            MarkAsReadAsync(
                Guid notificationId,
                CancellationToken cancellationToken = default)
        {
            if (!_currentUser.UserId.HasValue)
            {
                return ServiceResult<bool>.Failure(
                    "User is not authenticated.",
                    StatusCodes.Status401Unauthorized);
            }

            var notification =
                await _repository.GetByIdForUserAsync(
                    notificationId,
                    _currentUser.UserId.Value,
                    cancellationToken);

            if (notification is null)
            {
                return ServiceResult<bool>.Failure(
                    "Notification not found.",
                    StatusCodes.Status404NotFound);
            }

            notification.MarkAsRead(
                DateTimeOffset.UtcNow);

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            return ServiceResult<bool>.Success(
                true,
                "Notification marked as read.");
        }

        public async Task<Notification>
            CreateNotificationAsync(
                Guid userId,
                NotificationType type,
                string message,
                CancellationToken cancellationToken = default)
        {
            var notification =
                Notification.CreateNotification(
                    userId,
                    type,
                    message);

            await _repository.AddNotificationAsync(
                notification,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            return notification;
        }
    }
}