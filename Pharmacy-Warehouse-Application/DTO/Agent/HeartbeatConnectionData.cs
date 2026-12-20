using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Agent
{
    public class HeartbeatConnectionData
    {
        public WarehouseConnection Connection { get; init; } = null!;

        public Guid WarehouseId { get; init; }

        public bool WarehouseIsActive { get; init; }

        public bool UserIsActive { get; init; }
    }
}
