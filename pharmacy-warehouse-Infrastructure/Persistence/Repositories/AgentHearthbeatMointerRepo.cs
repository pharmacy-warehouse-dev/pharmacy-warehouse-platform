using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{

    public sealed class AgentHearthbeatMointerRepo : IAgentHeartbeatMonitorRepository
    {
        private readonly ApplicationDbContext _context;

        public AgentHearthbeatMointerRepo(ApplicationDbContext context) => _context = context;

        public async Task<IReadOnlyList<WarehouseConnection>> GetStaleConnectionsAsync(
            DateTimeOffset cutoff,
            CancellationToken cancellationToken = default) =>
            await _context.WarehouseConnections
                .Where(x =>
                    x.Status == ConnectionState.Online &&
                    x.LastHeartbeatAt != null &&
                    x.LastHeartbeatAt < cutoff)
                .ToListAsync(cancellationToken);
    }
}