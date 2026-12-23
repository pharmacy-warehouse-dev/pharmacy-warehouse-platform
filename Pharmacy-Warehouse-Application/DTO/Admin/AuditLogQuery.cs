using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Admin;

public sealed class AuditLogQuery
{
    public Guid? ActorId { get; init; }

    [StringLength(100)]
    public string? EntityType { get; init; }

    public Guid? EntityId { get; init; }

    [StringLength(100)]
    public string? Action { get; init; }

    public DateTimeOffset? From { get; init; }

    public DateTimeOffset? To { get; init; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
