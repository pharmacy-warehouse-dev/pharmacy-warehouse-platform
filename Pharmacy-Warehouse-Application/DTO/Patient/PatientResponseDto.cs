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
        public Guid UserId { get; init; }
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string PhoneNumber { get; init; } = string.Empty;
        public string? WhatsappPhone { get; init; }
        public string Governorate { get; init; } = string.Empty;
        public string District { get; init; } = string.Empty;
        public string Street { get; init; } = string.Empty;
        public string Landmark { get; init; } = string.Empty;
        public GeoPointDto? Location { get; init; }
    }
}
