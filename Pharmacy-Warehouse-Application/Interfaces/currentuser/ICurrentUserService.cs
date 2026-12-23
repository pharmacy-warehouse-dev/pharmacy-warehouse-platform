using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.currentuser
{
    public interface ICurrentUserService
    {
        Guid? UserId { get; }

        bool IsAuthenticated { get; }

        string? IpAddress { get; }
    }
}
