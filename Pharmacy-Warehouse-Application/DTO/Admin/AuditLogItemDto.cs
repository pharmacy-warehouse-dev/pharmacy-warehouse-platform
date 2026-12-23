namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AuditLogItemDto
{
    public Guid Id { get; init; }
    public Guid ActorAdminId { get; init; }
    public string Action { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public string? BeforeStatus { get; init; }
    public string? AfterStatus { get; init; }
    public string? Reason { get; init; }
    public string? IpAddress { get; init; }
    public DateTime CreatedAt { get; init; }
}
