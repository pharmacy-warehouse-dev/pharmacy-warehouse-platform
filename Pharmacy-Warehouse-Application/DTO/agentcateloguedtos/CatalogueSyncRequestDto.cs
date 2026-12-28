using pharmacy_warehouse_Domain.Enums.agentcatelogueenums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.agentcateloguedtos
{
    // One catalogue sync batch sent by the Local Agent (sync up).
    // The warehouse is taken from the authenticated token, never
    // from the body, so an agent can only sync its own catalogue.
    public sealed class CatalogueSyncRequestDto
    {
        // Client-generated key for this batch. Re-sending the same
        // key returns the stored result instead of applying twice.
        [Required, StringLength(128, MinimumLength = 1)]
        public string? IdempotencyKey { get; init; }

        [Required, StringLength(64, MinimumLength = 1)]
        public string? AgentVersion { get; init; }

        // Initial, IncrementalUpdate or Manual. OrderInjection and
        // Retry are not catalogue triggers and are rejected.
        [Required]
        public SyncTrigger? Trigger { get; init; }

        // True when Items is the warehouse's complete catalogue:
        // items missing from the batch are marked DeletedFromSource.
        // False for an incremental batch of changed items only.
        public bool IsFullSync { get; init; }

        [StringLength(64)]
        public string? SchemaMappingVersion { get; init; }

        [StringLength(512)]
        public string? SourceCursorBefore { get; init; }

        [StringLength(512)]
        public string? SourceCursorAfter { get; init; }

        [Required]
        [MinLength(1, ErrorMessage = "At least one item is required.")]
        [MaxLength(5000, ErrorMessage = "A sync batch cannot exceed 5000 items.")]
        public IReadOnlyList<CatalogueSyncItemDto>? Items { get; init; }
    }

  


}
