using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.InterfacesRepo;
using pharmacy_warehouse_Domain.Enums.AgentEnum;
using pharmacy_warehouse_Domain.Models;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories;


public sealed class AgentHeartbeatMonitorRepository : IAgentHeartbeatMonitorRepository
{
    private readonly ApplicationDbContext _context;

    public AgentHeartbeatMonitorRepository(ApplicationDbContext context) => _context = context;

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