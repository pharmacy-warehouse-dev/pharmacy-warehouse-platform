using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.WarehouseServiceArea
{
    public   class CreateWarehouseServiceAreaDto
    {
        [Required, MinLength(1)]

        public List<List<GeoCoordinateDto>> Rings { get; init; } = new();
    }
}
