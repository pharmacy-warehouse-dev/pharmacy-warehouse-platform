using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea
{
    public   class WarehouseServiceAreaResponseDto
    {
        public Guid Id { get; init; }
        public Guid WarehouseId { get; init; }
        public List<List<GeoCoordinateDto>> Rings { get; init; } = new();
        public Guid? ApprovedByAdminId { get; init; }
        public DateTimeOffset? ApprovedAt { get; init; }
        public bool IsActive { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }
}
