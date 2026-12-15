using NetTopologySuite;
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

      
        public void ReplacePolygon(
        IEnumerable<(double Latitude, double Longitude)> points)
        {
            if (IsActive)
                throw new InvalidOperationException(
                    "Deactivate the service area before replacing the polygon.");

            Polygon = CreatePolygon(points);

            ApprovedByAdminId = null;
            ApprovedAt = null;
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

      

       

        public bool CoversLocation(double latitude, double longitude)
        {
            ValidateCoordinates(latitude, longitude);

            var point = new Point(longitude, latitude)
            {
                SRID = 4326
            };

            return IsActive && Polygon.Covers(point);
        }

        private static Polygon CreatePolygon(
            IEnumerable<(double Latitude, double Longitude)> points)
        {
            ArgumentNullException.ThrowIfNull(points);

            var inputPoints = points.ToList();

             if (inputPoints.Count < 3)
                throw new ArgumentException(
                    "A polygon requires at least three points.",
                    nameof(points));

            foreach (var point in inputPoints)
                ValidateCoordinates(point.Latitude, point.Longitude);

            var coordinates = inputPoints
                .Select(point =>
                    new Coordinate(
                        point.Longitude,
                        point.Latitude))
                .ToList();

             if (!coordinates[0].Equals2D(coordinates[^1]))
                coordinates.Add(coordinates[0]);

            if (coordinates.Count < 4)
                throw new ArgumentException(
                    "A polygon ring must contain at least four coordinates.",
                    nameof(points));

            var geometryFactory = NtsGeometryServices
                .Instance
                .CreateGeometryFactory(srid: 4326);

            var linearRing = geometryFactory
                .CreateLinearRing(coordinates.ToArray());

            var polygon = geometryFactory.CreatePolygon(linearRing);

            if (!polygon.IsValid)
                throw new ArgumentException(
                    "The supplied points do not form a valid polygon.",
                    nameof(points));

            return polygon;
        }

        private static void ValidateCoordinates(
            double latitude,
            double longitude)
        {
            if (!double.IsFinite(latitude) ||
                latitude is < -90 or > 90)
            {
                throw new ArgumentOutOfRangeException(nameof(latitude));
            }

            if (!double.IsFinite(longitude) ||
                longitude is < -180 or > 180)
            {
                throw new ArgumentOutOfRangeException(nameof(longitude));
            }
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
