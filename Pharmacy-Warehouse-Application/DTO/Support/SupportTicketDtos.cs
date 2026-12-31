using System.ComponentModel.DataAnnotations;
using pharmacy_warehouse_Domain.Enums.supportenums;

namespace Pharmacy_Warehouse_Application.DTO.Support;

public sealed class CreateSupportTicketRequestDto
{
    [Required]
    public SupportTicketType? Type { get; init; }

    public Guid? OrderId { get; init; }

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Subject { get; init; }

    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Body { get; init; }
}

public sealed class SupportTicketListQuery
{
    public SupportTicketStatus? Status { get; init; }
    public SupportTicketType? Type { get; init; }

    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

public sealed class SupportTicketSummaryDto
{
    public Guid Id { get; init; }
    public Guid OpenedByUserId { get; init; }
    public SupportTicketType Type { get; init; }
    public Guid? OrderId { get; init; }
    public string? OrderNumber { get; init; }
    public string Subject { get; init; }
    public SupportTicketStatus Status { get; init; }
    public bool CancellationAgreed { get; init; }
    public bool IsOverdue { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public DateTime? ResolvedAt { get; init; }
}

public sealed class SupportTicketDetailDto
{
    public Guid Id { get; init; }
    public Guid OpenedByUserId { get; init; }
    public SupportTicketType Type { get; init; }
    public Guid? OrderId { get; init; }
    public string? OrderNumber { get; init; }
    public string Subject { get; init; }
    public SupportTicketStatus Status { get; init; }
    public bool CancellationAgreed { get; init; }
    public bool IsOverdue { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public DateTime? ResolvedAt { get; init; }
    public IReadOnlyList<SupportMessageDto> Messages { get; init; }
}

public sealed class SupportMessageDto
{
    public Guid Id { get; init; }
    public Guid SenderUserId { get; init; }
    public string Body { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class AddSupportMessageRequestDto
{
    [Required]
    [StringLength(4000, MinimumLength = 1)]
    public string Body { get; init; }
}

public sealed class ResolveSupportTicketRequestDto
{
    public bool CancelOrder { get; init; } = true;
}
