using pharmacy_warehouse_Domain.Enums.agentenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{

    public sealed class ConnectionEvent
    {
        private ConnectionEvent()
        {
        }

        private ConnectionEvent(
            Guid warehouseConnectionId,
            ConnectionEventType eventType,
            DateTimeOffset occurredAt,
            string details)
        {
            if (warehouseConnectionId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Warehouse connection id is required.",
                    nameof(warehouseConnectionId));
            }

            if (occurredAt == default)
            {
                throw new ArgumentException(
                    "Occurred date is required.",
                    nameof(occurredAt));
            }

            Id = Guid.NewGuid();
            WarehouseConnectionId = warehouseConnectionId;
            EventType = eventType;
            OccurredAt = occurredAt;
            Details = details?.Trim() ?? string.Empty;
        }

        public Guid Id { get; private set; }

        public Guid WarehouseConnectionId { get; private set; }

        public ConnectionEventType EventType { get; private set; }

        public DateTimeOffset OccurredAt { get; private set; }

        public string Details { get; private set; } = string.Empty;

        public WarehouseConnection WarehouseConnection { get; private set; }
            = null!;

        public static ConnectionEvent Connected(
            Guid warehouseConnectionId,
            DateTimeOffset occurredAt,
            DateTimeOffset heartbeatAt)
        {
            return new ConnectionEvent(
                warehouseConnectionId,
                ConnectionEventType.Connected,
                occurredAt,
                $"Warehouse connection established. " +
                $"Heartbeat received at: {heartbeatAt:O}.");
        }

        public static ConnectionEvent Disconnected(
            Guid warehouseConnectionId,
            DateTimeOffset occurredAt,
            DateTimeOffset? lastHeartbeatAt)
        {
            var lastHeartbeat =
                lastHeartbeatAt?.ToString("O") ?? "unknown";

            var details =
                $"Warehouse connection became offline. " +
                $"Last heartbeat: {lastHeartbeat}.";

            return new ConnectionEvent(
                warehouseConnectionId,
                ConnectionEventType.Disconnected,
                occurredAt,
                details);
        }

        public static ConnectionEvent Reconnected(
            Guid warehouseConnectionId,
            DateTimeOffset occurredAt,
            DateTimeOffset heartbeatAt)
        {
            return new ConnectionEvent(
                warehouseConnectionId,
                ConnectionEventType.Reconnected,
                occurredAt,
                $"Warehouse connection became online. " +
                $"Heartbeat received at: {heartbeatAt:O}.");
        }
    }
}
