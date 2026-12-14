using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Pharmacy
{
    public sealed class PharmacyMemberResponseDto
    {
        public Guid Id { get; init; }
        public Guid PharmacyId { get; init; }
        public Guid UserId { get; init; }
        public ResponseUserDto User { get; init; } = new();
        public MemberRole MembershipRole { get; init; }
        public string? BranchName { get; init; }
        public bool IsActive { get; init; }
    }
}
