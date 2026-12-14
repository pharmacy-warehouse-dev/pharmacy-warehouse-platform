using NetTopologySuite.Geometries;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class WarehouseServiceArea 
    {
        private WarehouseServiceArea()
        {
        }

        public WarehouseServiceArea(
            Guid id,
            Guid warehouseId,
            Polygon polygon)
        {
            if (id == Guid.Empty)
                throw new ArgumentException(
                    "Service area id is required.",
                    nameof(id));

            if (warehouseId == Guid.Empty)
                throw new ArgumentException(
                    "Warehouse id is required.",
                    nameof(warehouseId));

            if (polygon is null || polygon.IsEmpty)
                throw new ArgumentException(
                    "A valid polygon is required.",
                    nameof(polygon));

            Id = id;
            WarehouseId = warehouseId;
            Polygon = polygon;
            IsActive = false;
        }

        public Guid Id { get; private set; }

        public Guid WarehouseId { get; private set; }

        public Polygon Polygon { get; private set; } = null!;

        public Guid? ApprovedByAdminId { get; private set; }

        public DateTimeOffset? ApprovedAt { get; private set; }

        public bool IsActive { get; private set; }

        public Warehouse Warehouse { get; private set; } = null!;

        public User? ApprovedByAdmin { get; private set; }
        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; private set; }

        protected void MarkAsUpdated() => UpdatedAt = DateTime.UtcNow;
        public void Approve(Guid approvedByAdminId)
        {
            if (approvedByAdminId == Guid.Empty)
                throw new ArgumentException(
                    "Approved admin id is required.",
                    nameof(approvedByAdminId));

            if (Polygon is null || Polygon.IsEmpty)
                throw new InvalidOperationException(
                    "A valid polygon is required before approval.");

            ApprovedByAdminId = approvedByAdminId;
            ApprovedAt = DateTimeOffset.UtcNow;
            IsActive = true;
            MarkAsUpdated();
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "warehouse service area is already inactive.");
            IsActive = false;
            MarkAsUpdated();
        }

        public void ReplacePolygon(Polygon polygon)
        {
            if (polygon is null || polygon.IsEmpty)
                throw new ArgumentException(
                    "A valid polygon is required.",
                    nameof(polygon));

            if (IsActive)
                throw new InvalidOperationException(
                    "Active service area must be deactivated before replacing its polygon.");

            if (polygon.SRID != 4326)
                polygon.SRID = 4326;
            Polygon = polygon;
            ApprovedByAdminId = null;
            ApprovedAt = null;
            MarkAsUpdated();
        }
        public bool CanBeActivated()
        {
            return !IsActive
                && Polygon is not null
                && !Polygon.IsEmpty
                && Polygon.IsValid;
        }
        public bool CoversLocation(Point location)
        {
            if (!IsActive)
                return false;

            return Polygon.Contains(location);
        }
    }
}
