using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea
{
    public   class GeoCoordinateDto
    {
        [Range(-90, 90)]
        public double Latitude { get; init; }

        [Range(-180, 180)]
        public double Longitude { get; init; }
    }
}
