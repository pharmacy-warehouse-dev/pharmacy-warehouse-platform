using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{
    public   class WarehouseResponseDto
    {
        public Guid Id { get; init; }
        public int PublicId { get; init; }
        public string UserName { get; init; } = string.Empty;
        public string PhoneNumber { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Governorate { get; init; } = string.Empty;
        public string Address { get; init; } = string.Empty;
        public string OwnerPhone { get; init; } = string.Empty;
        public string WhatsappPhone { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public ApprovalState ApprovalStatus { get; init; }
        public bool IsActive { get; init; }
        public bool SearchVisible { get; init; }
        public bool CanReceiveOrders { get; init; }
        public bool CreditPurchaseEnabled { get; init; }
        public decimal CommissionPercentage { get; init; }
        public decimal MinOrderAmount { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime? UpdatedAt { get; init; }
    }
}
