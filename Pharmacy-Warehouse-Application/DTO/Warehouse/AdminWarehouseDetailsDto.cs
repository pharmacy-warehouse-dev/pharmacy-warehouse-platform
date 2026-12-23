using Pharmacy_Warehouse_Application.DTO.Auth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{
    public sealed class AdminWarehouseDetailsDto
    {
        public ResponseUserDto User { get; init; } = new();
        public WarehouseCurrentUserDetailsDto Warehouse { get; init; } = new();
        public Guid? CreatedByAdminId { get; init; }
        public Guid? ReviewedByAdminId { get; init; }
        public string? RejectionReason { get; init; }
        public string? DeactivationReason { get; init; }
        public DateTime? ReviewedAt { get; init; }
    }
}