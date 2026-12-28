using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea
{
    public sealed class WarehouseServiceAreaDetailsDto
    {
        public Guid Id { get; init; }
        public Guid WarehouseId { get; init; }
        public IReadOnlyList<GeoCoordinateDto> Polygon { get; init; }
            = Array.Empty<GeoCoordinateDto>();

        // Pending, Approved or Rejected, derived from the review fields.
        public string ReviewStatus { get; init; } = string.Empty;
        public bool IsActive { get; init; }
        public Guid? ReviewedByAdminId { get; init; }
        public DateTimeOffset? ReviewedAt { get; init; }
        public string? RejectionReason { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }
}
