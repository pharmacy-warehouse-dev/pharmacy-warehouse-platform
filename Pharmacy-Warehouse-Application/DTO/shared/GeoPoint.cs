using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.shared
{
    public class GeoPointDto
    {
        [Required(ErrorMessage = "Latitude is required.")]
        [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90.")]
        public double? Latitude { get; init; }

        [Required(ErrorMessage = "Longitude is required.")]
        [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180.")]
        public double? Longitude { get; init; }
    }
}
