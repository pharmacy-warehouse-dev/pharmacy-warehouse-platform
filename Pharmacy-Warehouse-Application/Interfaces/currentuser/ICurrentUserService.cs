using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using pharmacy_warehouse_Domain.Enums.UserEnums;

namespace Pharmacy_Warehouse_Application.Interfaces.currentuser
{
    public interface ICurrentUserService
    {
        Guid? UserId { get; }

        MemberRole? MemberRole { get; }

        Guid? ParentPharmacyId { get; }

        Guid? BranchId { get; }

        bool IsAuthenticated { get; }

        string? IpAddress { get; }
    }
}
