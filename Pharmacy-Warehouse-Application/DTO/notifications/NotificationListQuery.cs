
using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.notifications
{
    public sealed class NotificationListQuery : pagination
    {
        public bool? IsRead { get; init; }

        public DateTimeOffset? ReadAtFrom { get; init; }

        public DateTimeOffset? ReadAtTo { get; init; }

        public DateTimeOffset? SentAtFrom { get; init; }

        public DateTimeOffset? SentAtTo { get; init; }

        public DateTimeOffset? CreatedAtFrom { get; init; }

        public DateTimeOffset? CreatedAtTo { get; init; }
    }
}
