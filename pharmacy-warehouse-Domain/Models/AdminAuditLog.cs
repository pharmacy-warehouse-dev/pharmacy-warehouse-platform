namespace pharmacy_warehouse_Domain.Models;

public sealed class AdminAuditLog
{
    private AdminAuditLog()
    {
    }

    private AdminAuditLog(Guid actorAdminId, string action, string entityType, Guid entityId,
        string? beforeStatus, string? afterStatus, string? reason, string? ipAddress)
    {
        Id = Guid.NewGuid();
        ActorAdminId = actorAdminId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        BeforeStatus = beforeStatus;
        AfterStatus = afterStatus;
        Reason = reason;
        IpAddress = ipAddress;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid ActorAdminId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string? BeforeStatus { get; private set; }
    public string? AfterStatus { get; private set; }
    public string? Reason { get; private set; }
    public string? IpAddress { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public static AdminAuditLog Create(Guid actorAdminId, string action, string entityType, Guid entityId,
        string? beforeStatus = null, string? afterStatus = null, string? reason = null, string? ipAddress = null)
    {
        if (actorAdminId == Guid.Empty)
            throw new ArgumentException("Actor admin id is required.", nameof(actorAdminId));

        if (entityId == Guid.Empty)
            throw new ArgumentException("Entity id is required.", nameof(entityId));

        var normalizedAction = NormalizeRequired(action, nameof(action), 100);
        var normalizedEntityType = NormalizeRequired(entityType, nameof(entityType), 100);
        var normalizedBeforeStatus = NormalizeOptional(beforeStatus, nameof(beforeStatus), 100);
        var normalizedAfterStatus = NormalizeOptional(afterStatus, nameof(afterStatus), 100);
        var normalizedReason = NormalizeOptional(reason, nameof(reason), 1000);
        var normalizedIpAddress = NormalizeOptional(ipAddress, nameof(ipAddress), 45);

        return new AdminAuditLog(actorAdminId, normalizedAction, normalizedEntityType, entityId, normalizedBeforeStatus,
            normalizedAfterStatus, normalizedReason, normalizedIpAddress);
    }

    private static string NormalizeRequired(string? value, string parameterName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A value is required.", parameterName);

        var normalizedValue = value.Trim();
        if (normalizedValue.Length > maxLength)
            throw new ArgumentException($"Value cannot exceed {maxLength} characters.", parameterName);

        return normalizedValue;
    }

    private static string? NormalizeOptional(string? value, string parameterName, int maxLength)
    {
        if (value is null)
            return null;

        var normalizedValue = value.Trim();
        if (normalizedValue.Length > maxLength)
            throw new ArgumentException($"Value cannot exceed {maxLength} characters.", parameterName);

        return normalizedValue;
    }
}
