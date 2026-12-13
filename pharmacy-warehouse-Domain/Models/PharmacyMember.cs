using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public class PharmacyMember
    {
        private PharmacyMember()
        {
        }

        public PharmacyMember(
            Guid id,
            Guid pharmacyId,
            Guid userId,
            MemberRole membershipRole,
            string? branchName = null)
        {
            if (id == Guid.Empty)
                throw new ArgumentException(
                    "Member id is required.",
                    nameof(id));

            if (pharmacyId == Guid.Empty)
                throw new ArgumentException(
                    "Pharmacy id is required.",
                    nameof(pharmacyId));

            if (userId == Guid.Empty)
                throw new ArgumentException(
                    "User id is required.",
                    nameof(userId));

            Id = id;
            PharmacyId = pharmacyId;
            UserId = userId;
            IsActive = true;

            ChangeRole(membershipRole);
            ChangeBranch(branchName);
        }

        public Guid Id { get; private set; }

        public Guid PharmacyId { get; private set; }

        public Guid UserId { get; private set; }

        public MemberRole MembershipRole { get; private set; }

        public string? BranchName { get; private set; }

        public bool IsActive { get; private set; } = true;

        public Pharmacy Pharmacy { get; private set; } = null!;

        public User User { get; private set; } = null!;

        public bool IsPharmacyAdmin()
        {
            return MembershipRole == MemberRole.PharmacyAdmin;
        }

        public bool IsBranchEmployee()
        {
            return MembershipRole == MemberRole.BranchEmployee;
        }

        public void Activate()
        {
            if (IsActive)
                throw new InvalidOperationException(
                    "pharmacy member is already active.");
            IsActive = true;
        }

        public void Deactivate()
        {
            if (!IsActive)
                throw new InvalidOperationException(
                    "pharmacy member is already inactive.");
            IsActive = false;
        }
        public void ChangeRole(MemberRole membershipRole)
        {
            if (!Enum.IsDefined(membershipRole))
                throw new ArgumentException("Invalid membership role.");

           

            MembershipRole = membershipRole;
 
        }
        public void ChangeBranch(string? branchName)
        {
            if (MembershipRole == MemberRole.BranchEmployee &&
                string.IsNullOrWhiteSpace(branchName))
            {
                throw new ArgumentException(
                    "Branch name is required for a branch employee.",
                    nameof(branchName));
            }

            BranchName = string.IsNullOrWhiteSpace(branchName)
                ? null
                : branchName.Trim();
        }

        public bool CanManageMembers()
        {
            return IsActive &&
                   MembershipRole == MemberRole.PharmacyAdmin;
        }
    }
}
