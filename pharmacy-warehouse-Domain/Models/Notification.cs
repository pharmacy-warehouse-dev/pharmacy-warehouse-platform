using pharmacy_warehouse_Domain.Enums.agentenum;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{

    public sealed class Notification
    {
        private Notification()
        {
        }

        private Notification(
            Guid userId,
            NotificationType type,
            string message,
            DateTimeOffset createdAt)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException(
                    "User id is required.",
                    nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException(
                    "Notification message is required.",
                    nameof(message));
            }

            Id = Guid.NewGuid();
            UserId = userId;
            Type = type;
            Message = message.Trim();
            CreatedAt = createdAt;
            NextAttemptAt = createdAt;
        }

        public Guid Id { get; private set; }

        public Guid UserId { get; private set; }

        public NotificationType Type { get; private set; }

        public string Message { get; private set; }
            = string.Empty;

        public DateTimeOffset CreatedAt { get; private set; }

        public DateTimeOffset? ReadAt { get; private set; }

        public bool IsRead =>
            ReadAt.HasValue;

        public DateTimeOffset? SentAt { get; private set; }

        public int AttemptCount { get; private set; }

        public DateTimeOffset NextAttemptAt { get; private set; }

        public DateTimeOffset? LastAttemptAt { get; private set; }

        public string? LastError { get; private set; }

        public DateTimeOffset? ProcessingUntil
        {
            get;
            private set;
        }

        public User User { get; private set; }
            = null!;

        public static Notification CreateNotification(
            Guid userId,
            NotificationType type,
            string message,
            DateTimeOffset? createdAt = null)
        {
            return new Notification(
                userId,
                type,
                message,
                createdAt ?? DateTimeOffset.UtcNow);
        }

        public static Notification CreateWhatsApp(
            Guid warehouseUserId,
            string message,
            DateTimeOffset createdAt)
        {
            return new Notification(
                warehouseUserId,
                NotificationType.WhatsApp,
                message,
                createdAt);
        }

        public void MarkAsRead(
            DateTimeOffset readAt)
        {
            ReadAt ??= readAt;
        }

        public bool IsPending(
            DateTimeOffset now)
        {
            return SentAt is null &&
                   NextAttemptAt <= now &&
                   (ProcessingUntil is null ||
                    ProcessingUntil <= now);
        }

        public bool TryClaim(
            DateTimeOffset now,
            TimeSpan lockDuration)
        {
            if (SentAt is not null)
            {
                return false;
            }

            if (NextAttemptAt > now)
            {
                return false;
            }

            if (ProcessingUntil is not null &&
                ProcessingUntil > now)
            {
                return false;
            }

            ProcessingUntil = now.Add(lockDuration);
            LastAttemptAt = now;

            return true;
        }

        public void MarkAsSent(
            DateTimeOffset sentAt)
        {
            if (SentAt is not null)
            {
                return;
            }

            SentAt = sentAt;
            ProcessingUntil = null;
            LastError = null;
        }

        public void MarkAsFailed(
            string error,
            DateTimeOffset now,
            TimeSpan retryDelay)
        {
            AttemptCount++;
            LastAttemptAt = now;
            LastError = error;
            NextAttemptAt = now.Add(retryDelay);
            ProcessingUntil = null;
        }

        public bool IsSent()
        {
            return SentAt is not null;
        }
    }
}
