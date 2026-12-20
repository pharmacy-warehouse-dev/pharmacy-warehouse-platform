
using pharmacy_warehouse_Domain.Enums.deviceplatform;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public sealed class UserDeviceToken
    {
        private UserDeviceToken()
        {
        }

        private UserDeviceToken(
            Guid userId,
            DevicePlatform platform,
            string token,
            DateTime createdAt)
        {
            Id = Guid.NewGuid();
            UserId = userId;
            Platform = platform;
            Token = token;
            CreatedAt = createdAt;
            LastUsedAt = createdAt;
            IsActive = true;
        }

        public Guid Id { get; private set; }

        public Guid UserId { get; private set; }

        public string Token { get; private set; }
            = string.Empty;

        public DevicePlatform Platform { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime LastUsedAt { get; private set; }

        public bool IsActive { get; private set; } = true;

        public User User { get; private set; }
            = null!;

        public static UserDeviceToken Create(
            Guid userId,
            string token,
            DevicePlatform platform,
            DateTime now)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException(
                    "User id is required.",
                    nameof(userId));
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException(
                    "Device token is required.",
                    nameof(token));
            }

            if (!Enum.IsDefined(
                    typeof(DevicePlatform),
                    platform))
            {
                throw new ArgumentException(
                    "Invalid device platform.",
                    nameof(platform));
            }

            return new UserDeviceToken(
                userId,
                platform,
                token.Trim(),
                now);
        }

        public void Update(
            DevicePlatform platform,
            DateTime now)
        {
            if (!Enum.IsDefined(
                    typeof(DevicePlatform),
                    platform))
            {
                throw new ArgumentException(
                    "Invalid device platform.",
                    nameof(platform));
            }

            Platform = platform;
            LastUsedAt = now;
            IsActive = true;
        }

        public void Touch(DateTime now)
        {
            LastUsedAt = now;
            IsActive = true;
        }

        public void Deactivate(DateTime now)
        {
            IsActive = false;
            LastUsedAt = now;
        }

        public void Activate(DateTime now)
        {
            IsActive = true;
            LastUsedAt = now;
        }
    }
}