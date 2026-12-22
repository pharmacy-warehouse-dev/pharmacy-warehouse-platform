using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.Agent;
using Pharmacy_Warehouse_Application.DTO.Warehouse;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public sealed class WarehouseConnectionRepo : Repository<WarehouseConnection>, IWarehouseConnectionRepo
    {
        private readonly ApplicationDbContext _db;

        public WarehouseConnectionRepo(ApplicationDbContext db) : base(db) => _db = db;

        public async Task<HeartbeatConnectionData?> GetWarehouseConnectionByWarehouseIdAsync(
            Guid warehouseId,
            CancellationToken cancellationToken = default)
        {
            return await _db.WarehouseConnections
              .Where(x => x.WarehouseId == warehouseId)
              .Select(x => new HeartbeatConnectionData
              {
                  Connection = x,
                  WarehouseId = x.WarehouseId,
                  WarehouseIsActive =
                      x.Warehouse.IsActive,

                  UserIsActive =
                      x.Warehouse.IsActiveUser
              })
              .SingleOrDefaultAsync(cancellationToken);
        }
        public async Task<WarehouseResponseDataDto?> GetWarehouseById(Guid warehouseId)
        {
            return await _db.Warehouses
                .Where(x => x.Id == warehouseId)
                .Select(x => new WarehouseResponseDataDto
                {
                    Id = x.Id,
                    isuseractive = x.IsActiveUser,
                    IsActive = x.IsActive
                })
                .SingleOrDefaultAsync();
        }
    }
}
