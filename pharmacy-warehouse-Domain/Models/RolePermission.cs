using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace pharmacy_warehouse_Domain.Models;

public class RolePermission : BaseEntity
{
    private RolePermission()
    {
    }

    public RolePermission(
        Guid roleId,
        Guid permissionId,
        bool isAllowed = true)
    {
        if (roleId == Guid.Empty)
            throw new ArgumentException(
                "Role id is required.",
                nameof(roleId));

        if (permissionId == Guid.Empty)
            throw new ArgumentException(
                "Permission id is required.",
                nameof(permissionId));

        RoleId = roleId;
        PermissionId = permissionId;
        IsAllowed = isAllowed;
    }

    public Guid RoleId { get; private set; }

    public Guid PermissionId { get; private set; }

    public bool IsAllowed { get; private set; } = true;

    public AppRole Role { get; private set; } = null!;

    public Permission Permission { get; private set; } = null!;

    public void Allow()
    {
        IsAllowed = true;
        MarkAsUpdated();
    }

    public void Deny()
    {
        IsAllowed = false;
        MarkAsUpdated();
    }
}