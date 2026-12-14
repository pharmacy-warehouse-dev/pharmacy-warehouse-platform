using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient
{
    public   class PatientResponseDto
    {
        public ResponseUserDto ResponseUserDto { get; set; }=new ResponseUserDto();
        public string WhatsappPhone { get; init; }= string.Empty;
        public string Governorate { get; init; } = string.Empty;
        public string District { get; init; } = string.Empty;
        public string Street { get; init; } = string.Empty;
        public string Landmark { get; init; } = string.Empty;
        public GeoPointDto Location { get; init; } = new GeoPointDto();
    }
}
