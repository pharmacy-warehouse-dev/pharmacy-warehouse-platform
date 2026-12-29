using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Common;

public sealed class PharmacyAccessContext
{
    public PharmacyAccessContext(Guid userId, MemberRole role, Pharmacy pharmacy, PharmacyEmployee? employee = null, PharmacyBranch? branch = null)
    {
        UserId = userId;
        Role = role;
        Pharmacy = pharmacy;
        Employee = employee;
        Branch = branch;
    }

    public Guid UserId { get; }
    public MemberRole Role { get; }
    public Pharmacy Pharmacy { get; }
    public PharmacyEmployee? Employee { get; }
    public PharmacyBranch? Branch { get; }
    public bool IsPharmacyAdmin => Role == MemberRole.PharmacyAdmin;
    public bool IsBranchEmployee => Role == MemberRole.BranchEmployee;
    public bool CanOperate => Pharmacy.CanOperate() && (IsPharmacyAdmin || Employee?.IsAccountActive() == true && Branch?.CanOperate() == true);
}
