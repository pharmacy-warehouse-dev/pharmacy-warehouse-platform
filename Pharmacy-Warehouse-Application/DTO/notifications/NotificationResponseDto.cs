
using pharmacy_warehouse_Domain.Enums.agentenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.notifications
{
    public sealed class NotificationResponseDto
    {
        public Guid Id { get; init; }

        public NotificationType Type { get; init; }

        public string Message { get; init; }
            = string.Empty;

        public DateTimeOffset CreatedAt { get; init; }

        public DateTimeOffset? SentAt { get; init; }

        public bool IsRead { get; init; }

        public DateTimeOffset? ReadAt { get; init; }
    }
}
