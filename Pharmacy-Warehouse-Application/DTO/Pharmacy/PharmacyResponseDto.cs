using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.shared;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy
{
    public   class PharmacyResponseDto
    {
      
        public ResponseUserDto User { get; init; } = new();
        public string Name { get; init; } = string.Empty;
        public string OwnerPhone { get; init; } = string.Empty;
        public string PurchasingManagerPhone { get; init; } = string.Empty;
        public string WhatsappPhone { get; init; } = string.Empty;
        public string Governorate { get; init; } = string.Empty;
        public string DistrictOrMarkaz { get; init; } = string.Empty;
        public string Street { get; init; } = string.Empty;
        public string LicensePhoto { get; init; } = string.Empty;
        public GeoPointDto Location { get; init; } = new();
        public ApprovalStatus ApprovalStatus { get; init; }
        public string? RejectionReason { get; init; }
        public bool IsActive { get; init; }
        public bool IsOwner { get; init; }
        public Guid? ParentPharmacyId { get; init; }
        public Guid? ReviewedByAdminId { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }

}
