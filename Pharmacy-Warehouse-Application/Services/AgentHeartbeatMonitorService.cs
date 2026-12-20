using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    public sealed class AgentHeartbeatMonitorService
        : IAgentHeartbeatMonitorService
    {
        private static readonly TimeSpan HeartbeatTimeout =
            TimeSpan.FromSeconds(150);

        private readonly IAgentHeartbeatMonitorRepository
            _monitorRepository;

        private readonly ICancellableRepository<ConnectionEvent>
            _eventRepository;

        private readonly ICancellableRepository<Notification>
            _notificationRepository;

        private readonly ICancellableUnitOfWork
            _unitOfWork;

        public AgentHeartbeatMonitorService(
            IAgentHeartbeatMonitorRepository monitorRepository,
            ICancellableRepository<ConnectionEvent> eventRepository,
            ICancellableRepository<Notification> notificationRepository,
            ICancellableUnitOfWork unitOfWork)
        {
            _monitorRepository = monitorRepository;
            _eventRepository = eventRepository;
            _notificationRepository = notificationRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task CheckDisconnectedAgentsAsync(
            CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            var cutoff = now - HeartbeatTimeout;

            var staleConnections =
                await _monitorRepository.GetStaleConnectionsAsync(
                    cutoff,
                    cancellationToken);

            if (staleConnections.Count == 0)
            {
                return;
            }

            var changedConnections = 0;

            foreach (var connection in staleConnections)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var lastHeartbeatAt =
                    connection.LastHeartbeatAt;

                var becameOffline =
                    connection.MarkOfflineIfStale(
                        now,
                        HeartbeatTimeout);

                if (!becameOffline)
                {
                    continue;
                }

                changedConnections++;

                var disconnectedEvent =
                    ConnectionEvent.Disconnected(
                        connection.Id,
                        now,
                        lastHeartbeatAt);

                await _eventRepository.AddAsync(
                    disconnectedEvent,
                    cancellationToken);


                var notificationMessage =
                    "Warehouse connection disconnected. " +
                    $"WarehouseId: {connection.WarehouseId}. " +
                    $"Last heartbeat: " +
                    $"{lastHeartbeatAt?.ToString("O") ?? "unknown"}.";

                var notification =
                    Notification.CreateWhatsApp(
                        connection.WarehouseId,
                        notificationMessage,
                        now);

                await _notificationRepository.AddAsync(
                    notification,
                    cancellationToken);
            }

            if (changedConnections == 0)
            {
                return;
            }

            try
            {
                /*
                 * SaveChanges واحدة تحفظ كل التغييرات ذريًا:
                 *
                 * - Status = Offline
                 * - DisconnectedAt
                 * - Disconnected Event
                 * - Pending Notification
                 */
                await _unitOfWork.SaveChangesAsync(
                    cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                /*
                 * حصل Heartbeat متزامن وكسب السباق.
                 *
                 * التعديلات الحالية لن يتم حفظها،
                 * والـ Worker سيعيد الفحص في الدورة القادمة.
                 */
            }
        }
    }
}