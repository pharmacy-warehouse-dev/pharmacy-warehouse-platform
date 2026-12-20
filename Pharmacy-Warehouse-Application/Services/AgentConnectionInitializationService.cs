using Pharmacy_Warehouse_Application.Interfaces.Agent;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{

    public sealed class AgentConnectionInitializationService
        : IAgentConnectionInitializationService
    {
        private readonly ICancellableRepository<WarehouseConnection>
            _connectionRepository;

        public AgentConnectionInitializationService(
            ICancellableRepository<WarehouseConnection> connectionRepository)
        {
            _connectionRepository = connectionRepository;
        }

        public async Task<WarehouseConnection> InitializeAsync(
            Guid warehouseId,
            ConnectionMode mode,
            string agentVersion,
            CancellationToken cancellationToken = default)
        {
            if (warehouseId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Warehouse id is required.",
                    nameof(warehouseId));
            }

            if (string.IsNullOrWhiteSpace(agentVersion))
            {
                throw new ArgumentException(
                    "Agent version is required.",
                    nameof(agentVersion));
            }

            var existingConnection =
                await _connectionRepository.FirstOrDefaultAsync(
                    x => x.WarehouseId == warehouseId,
                    cancellationToken);

            if (existingConnection is not null)
            {
                return existingConnection;
            }

            var connection = new WarehouseConnection(
                warehouseId,
                mode,
                agentVersion);

            await _connectionRepository.AddAsync(
                connection,
                cancellationToken);

            // لا يتم الحفظ هنا؛ AgentHeartbeatService يحفظ الاتصال والحدث معًا.
            return connection;
        }
    }
}