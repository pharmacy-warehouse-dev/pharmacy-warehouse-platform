using pharmacy_warehouse_Domain.Enums.agentenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class WarehouseConnection
    {
        private WarehouseConnection()
        {
        }

        public WarehouseConnection(
            Guid warehouseId,
            ConnectionMode mode,
            string agentVersion)
        {
            if (warehouseId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Warehouse id is required.",
                    nameof(warehouseId));
            }

            if (string.IsNullOrWhiteSpace(agentVersion))
                throw new ArgumentException("Agent version is required.", nameof(agentVersion));

            Id = Guid.NewGuid();
            WarehouseId = warehouseId;
            Mode = mode;
            AgentVersion = agentVersion.Trim();

            Status = ConnectionState.Offline;
        }

        public Guid Id { get; private set; }

        public Guid WarehouseId { get; private set; }

        public ConnectionMode Mode { get; private set; }

        public ConnectionState Status { get; private set; }

        public string AgentVersion { get; private set; } = null!;

        public DateTimeOffset? LastHeartbeatAt { get; private set; }

        public DateTimeOffset? LastSyncAt { get; private set; }
        public DateTimeOffset? DisconnectedAt { get; private set; }

        public Warehouse Warehouse { get; private set; } = null!;

        public ICollection<ConnectionEvent> Events { get; private set; }
            = new List<ConnectionEvent>();

        public bool MarkOfflineIfStale(
            DateTimeOffset now,
            TimeSpan timeout)
        {
            if (timeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(timeout),
                    "Timeout must be greater than zero.");
            }

            if (Status != ConnectionState.Online)
            {
                return false;
            }

            if (LastHeartbeatAt is null)
            {
                return false;
            }

            if (now - LastHeartbeatAt.Value <= timeout)
            {
                return false;
            }

            Status = ConnectionState.Offline;
            DisconnectedAt = now;

            return true;
        }

        public bool RecordHeartbeat(
            DateTimeOffset now)
        {
            var reconnected =
                Status == ConnectionState.Offline &&
                LastHeartbeatAt is not null;

            LastHeartbeatAt = now;
            Status = ConnectionState.Online;

            if (reconnected)
            {
                DisconnectedAt = null;
            }

            return reconnected;
        }



        public void UpdateAgentVersion(string agentVersion)
        {
            if (string.IsNullOrWhiteSpace(agentVersion))
                throw new ArgumentException("Agent version is required.", nameof(agentVersion));

            AgentVersion = agentVersion.Trim();
        }

        public void RecordSync(DateTimeOffset now)
        {
            LastSyncAt = now;
        }

        public void ChangeMode(ConnectionMode mode)
        {
            Mode = mode;
        }
    }


}
