using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea
{
    // Admin draws the polygon as one ring of points; the closing
    // point may be omitted and is added by the domain.
    public sealed class UpsertWarehouseServiceAreaDto
    {
        [Required]
        [MinLength(3, ErrorMessage = "A service area requires at least three points.")]
        [MaxLength(1000)]
        public IReadOnlyList<GeoCoordinateDto>? Polygon { get; init; }
    }
}
