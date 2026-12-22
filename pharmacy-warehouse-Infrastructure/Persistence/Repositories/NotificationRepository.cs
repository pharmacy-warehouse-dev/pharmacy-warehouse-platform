
using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.notifications;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public sealed class NotificationRepository
         : INotificationRepository
    {
        private readonly ApplicationDbContext _context;

        public NotificationRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public Task<UserDeviceToken?> GetDeviceTokenAsync(
            string token,
            CancellationToken cancellationToken = default)
        {
            return _context.UserDeviceTokens
                .SingleOrDefaultAsync(
                    x => x.Token == token,
                    cancellationToken);
        }

        public async Task AddDeviceTokenAsync(
            UserDeviceToken deviceToken,
            CancellationToken cancellationToken = default)
        {
            await _context.UserDeviceTokens.AddAsync(
                deviceToken,
                cancellationToken);
        }

        public async Task<PagedResponse<NotificationResponseDto>>
            GetForUserAsync(
                Guid userId,
                NotificationListQuery query,
                CancellationToken cancellationToken = default)
        {
            IQueryable<Notification> notificationsQuery =
          _context.Notifications
              .AsNoTracking()
              .Where(x => x.UserId == userId);

            if (query.IsRead.HasValue)
            {
                notificationsQuery = query.IsRead.Value
                    ? notificationsQuery.Where(
                        x => x.ReadAt != null)
                    : notificationsQuery.Where(
                        x => x.ReadAt == null);
            }

            if (query.ReadAtFrom.HasValue)
            {
                notificationsQuery = notificationsQuery.Where(
                    x => x.ReadAt >= query.ReadAtFrom.Value);
            }

            if (query.ReadAtTo.HasValue)
            {
                notificationsQuery = notificationsQuery.Where(
                    x => x.ReadAt <= query.ReadAtTo.Value);
            }

            if (query.SentAtFrom.HasValue)
            {
                notificationsQuery = notificationsQuery.Where(
                    x => x.SentAt >= query.SentAtFrom.Value);
            }

            if (query.SentAtTo.HasValue)
            {
                notificationsQuery = notificationsQuery.Where(
                    x => x.SentAt <= query.SentAtTo.Value);
            }

            if (query.CreatedAtFrom.HasValue)
            {
                notificationsQuery = notificationsQuery.Where(
                    x => x.CreatedAt >= query.CreatedAtFrom.Value);
            }

            if (query.CreatedAtTo.HasValue)
            {
                notificationsQuery = notificationsQuery.Where(
                    x => x.CreatedAt <= query.CreatedAtTo.Value);
            }

            var totalCount =
                await notificationsQuery.CountAsync(
                    cancellationToken);

            var items =
                await notificationsQuery
                    .OrderByDescending(x => x.CreatedAt)
                    .Skip((query.PageNumber - 1) * query.PageSize)
                    .Take(query.PageSize)
                    .Select(x => new NotificationResponseDto
                    {
                        Id = x.Id,
                        Type = x.Type,
                        Message = x.Message,
                        CreatedAt = x.CreatedAt,
                        SentAt = x.SentAt,
                        ReadAt = x.ReadAt,
                        IsRead = x.ReadAt != null
                    })
                    .ToListAsync(cancellationToken);

            return new PagedResponse<NotificationResponseDto>
            {
                Items = items,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount
            };
        }

        public Task<Notification?> GetByIdForUserAsync(
            Guid notificationId,
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return _context.Notifications
                .SingleOrDefaultAsync(
                    x => x.Id == notificationId &&
                         x.UserId == userId,
                    cancellationToken);
        }

        public async Task AddNotificationAsync(
            Notification notification,
            CancellationToken cancellationToken = default)
        {
            await _context.Notifications.AddAsync(
                notification,
                cancellationToken);
        }
    }
}