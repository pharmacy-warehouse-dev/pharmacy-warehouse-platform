using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.Interfaces;
using Pharmacy_Warehouse_Application.InterfacesRepo;
using Pharmacy_Warehouse_Application.services.interfaces;
using pharmacy_warehouse_Domain.Enums.AgentEnum;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using pharmacy_warehouse_Domain.Models.pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.services.implementation
{


    public sealed class AgentConnectionInitializationService
        : IAgentConnectionInitializationService
    {
        private readonly IRepository<WarehouseConnection>
            _connectionRepository;

        public AgentConnectionInitializationService(
            IRepository<WarehouseConnection> connectionRepository)
        {
            _connectionRepository =
                connectionRepository;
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

            /*
             * هذه الحماية مفيدة لو تم استدعاء Initialize
             * أكثر من مرة داخل نفس Scope.
             */
            var existingConnection =
                await _connectionRepository
                    .FirstOrDefaultAsync(
                        x => x.WarehouseId == warehouseId);

            if (existingConnection is not null)
            {
                return existingConnection;
            }

            var connection =
                new WarehouseConnection(
                    warehouseId,
                    mode,
                    agentVersion);

            await _connectionRepository.AddAsync(
                connection,
                cancellationToken);

            /*
             * لا نعمل SaveChanges هنا.
             *
             * HeartbeatService هي التي ستعمل:
             * - RecordHeartbeat
             * - Connected Event
             * - SaveChanges
             */
            return connection;
        }
    }
}
