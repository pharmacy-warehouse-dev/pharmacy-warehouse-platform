using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.shared
{
    public   class GeoPointDto
    {
        [Required, Range(-90, 90)]
        public double? Latitude { get; init; }

        [Required, Range(-180, 180)]
        public double? Longitude { get; init; }
    }
}
