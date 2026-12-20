using pharmacy_warehouse_Domain.Enums.AgentEnum;
using System.ComponentModel.DataAnnotations;

namespace Pharmacy_Warehouse_Application.DTO.Agent
{
    public sealed class HeartbeatRequestDto
    {
        [Required]
        [StringLength(
            255,
            MinimumLength = 1,
            ErrorMessage = "AgentVersion is required.")]
        public string AgentVersion { get; init; } = string.Empty;

        public ConnectionMode? Mode { get; init; }
    }
}