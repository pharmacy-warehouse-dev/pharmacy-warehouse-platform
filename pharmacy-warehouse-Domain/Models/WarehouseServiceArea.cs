using NetTopologySuite;
using NetTopologySuite.Geometries;
using pharmacy_warehouse_Domain.Enums.UserEnums;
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

        public Guid? ReviewedByAdminId { get; private set; }

        public DateTimeOffset? ReviewedAt { get; private set; }

        public bool IsActive { get; private set; }

        public Warehouse Warehouse { get; private set; } = null!;
        public string? RejectionReason { get; private set; }

        public User? ReviewedByAdmin { get; private set; }
        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; private set; }

        public void Approve(
              Warehouse warehouse,
              Guid reviewedByAdminId)
        {
            EnsureWarehouse(warehouse);
            EnsureWarehouseActive(warehouse);
            EnsureNotReviewed();
            EnsureAdminId(reviewedByAdminId);
            EnsureValidPolygon();

            ReviewedByAdminId = reviewedByAdminId;
            ReviewedAt = DateTimeOffset.UtcNow;

            RejectionReason = null;
            IsActive = true;

            MarkAsUpdated();
        }

        public void Reject(
            Warehouse warehouse,
            Guid reviewedByAdminId,
            string reason)
        {
            EnsureWarehouse(warehouse);
            EnsureNotReviewed();
            EnsureAdminId(reviewedByAdminId);

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException(
                    "A rejection reason is required.", nameof(reason));

            var normalizedReason = reason.Trim();

            if (normalizedReason.Length > 1000)
                throw new ArgumentException(
                    "Rejection reason cannot exceed 1000 characters.",
                    nameof(reason));

            ReviewedByAdminId = reviewedByAdminId;
            ReviewedAt = DateTimeOffset.UtcNow;

            RejectionReason = normalizedReason;
            IsActive = false;

            MarkAsUpdated();
        }

        // Resubmission applies to ServiceArea only.
        // It does not change Warehouse approval status.
        public void ResubmitForReview(Warehouse warehouse)
        {
            EnsureWarehouse(warehouse);

            if (!ReviewedAt.HasValue ||
                string.IsNullOrWhiteSpace(RejectionReason))
            {
                throw new InvalidOperationException(
                    "Only a rejected service area can be resubmitted.");
            }

            EnsureValidPolygon();

            ReviewedByAdminId = null;
            ReviewedAt = null;
            RejectionReason = null;
            IsActive = false;

            MarkAsUpdated();
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "The service area is already inactive.");

            IsActive = false;
            MarkAsUpdated();
        }

        public void Reactivate()
        {
            if (!IsApproved())
                throw new InvalidOperationException(
                    "Only an approved service area can be reactivated.");

            if (IsActive)
                throw new InvalidOperationException(
                    "The service area is already active.");

            EnsureValidPolygon();

            IsActive = true;
            MarkAsUpdated();
        }

        public void ReplacePolygon(
            IEnumerable<(double Latitude, double Longitude)> points)
        {
            if (IsActive)
                throw new InvalidOperationException(
                    "Deactivate the service area before replacing its polygon.");

            Polygon = CreatePolygon(points);

            // Any geometry change invalidates previous review.
            ReviewedByAdminId = null;
            ReviewedAt = null;
            RejectionReason = null;

            IsActive = false;

            MarkAsUpdated();
        }

        public bool IsApproved()
        {
            return ReviewedAt.HasValue &&
                   ReviewedByAdminId.HasValue &&
                   ReviewedByAdminId.Value != Guid.Empty &&
                   string.IsNullOrWhiteSpace(RejectionReason) &&
                   Polygon is not null &&
                   !Polygon.IsEmpty &&
                   Polygon.IsValid &&
                   Polygon.SRID == 4326;
        }

        public bool IsApprovedAndActive()
        {
            return IsActive && IsApproved();
        }

        public bool CanBeActivated()
        {
            return !IsActive && IsApproved();
        }

        public bool CoversLocation(
            double latitude,
            double longitude)
        {
            ValidateCoordinates(latitude, longitude);

            if (!IsApprovedAndActive())
                return false;

            var point = new Point(longitude, latitude)
            {
                SRID = 4326
            };

            return Polygon.Covers(point);
        }

        public bool CoversLocation(Point location)
        {
            ArgumentNullException.ThrowIfNull(location);

            if (location.IsEmpty || location.SRID != 4326)
                throw new ArgumentException(
                    "A non-empty WGS84 point is required.",
                    nameof(location));

            if (!IsApprovedAndActive())
                return false;

            return Polygon.Covers(location);
        }

        private void EnsureWarehouse(Warehouse warehouse)
        {
            ArgumentNullException.ThrowIfNull(warehouse);

            if (warehouse.Id != WarehouseId)
                throw new InvalidOperationException(
                    "The provided warehouse does not own this service area.");
        }

        private void EnsureWarehouseActive(Warehouse warehouse)
        {
            if (!warehouse.IsActive)
                throw new InvalidOperationException(
                    "Cannot approve a service area for an inactive warehouse.");
        }

        private void EnsureNotReviewed()
        {
            if (ReviewedAt.HasValue)
                throw new InvalidOperationException(
                    "This service area has already been reviewed.");
        }

        private void EnsureValidPolygon()
        {
            if (Polygon is null ||
                Polygon.IsEmpty ||
                !Polygon.IsValid ||
                Polygon.SRID != 4326)
            {
                throw new InvalidOperationException(
                    "A valid WGS84 polygon is required.");
            }
        }

        private static void EnsureAdminId(Guid adminId)
        {
            if (adminId == Guid.Empty)
                throw new ArgumentException(
                    "Admin id is required.", nameof(adminId));
        }

        private void MarkAsUpdated()
        {
            UpdatedAt = DateTime.UtcNow;
        }

        private static Polygon ValidateAndNormalizePolygon(Polygon polygon)
        {
            ArgumentNullException.ThrowIfNull(polygon);

            if (polygon.IsEmpty ||
                !polygon.IsValid ||
                polygon.SRID != 4326)
            {
                throw new ArgumentException(
                    "A valid WGS84 polygon is required.",
                    nameof(polygon));
            }

            return polygon;
        }
        public static WarehouseServiceArea CreateWarehouseServiceArea(
    Guid id,
    Warehouse warehouse,
    IEnumerable<(double Latitude, double Longitude)> points)
        {
            ArgumentNullException.ThrowIfNull(warehouse);

            if (warehouse.Id == Guid.Empty)
                throw new ArgumentException(
                    "Warehouse id is required.",
                    nameof(warehouse));

            if (!warehouse.IsActive)
                throw new InvalidOperationException(
                    "Cannot create a service area for an inactive warehouse.");

            var polygon = CreatePolygon(points);

            var serviceArea = new WarehouseServiceArea(
                id,
                warehouse.Id,
                polygon);

            return serviceArea;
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
            {
                ValidateCoordinates(
                    point.Latitude,
                    point.Longitude);
            }

            var coordinates = inputPoints
                .Select(point => new Coordinate(
                    point.Longitude,
                    point.Latitude))
                .ToList();

            if (!coordinates[0].Equals2D(coordinates[^1]))
                coordinates.Add(coordinates[0]);

            if (coordinates.Count < 4)
                throw new ArgumentException(
                    "A polygon ring requires at least four coordinates.",
                    nameof(points));

            var geometryFactory =
                NtsGeometryServices.Instance.CreateGeometryFactory(
                    srid: 4326);

            var ring = geometryFactory.CreateLinearRing(
                coordinates.ToArray());

            var polygon = geometryFactory.CreatePolygon(ring);

            if (polygon.IsEmpty || !polygon.IsValid)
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
                throw new ArgumentOutOfRangeException(
                    nameof(latitude));
            }

            if (!double.IsFinite(longitude) ||
                longitude is < -180 or > 180)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(longitude));
            }
        }
    }
}
