using pharmacy_warehouse_Domain.Enums.AgentEnum;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Agent
{

    public sealed class InitializeAgentConnectionRequestDto
    {
        [Required]
        [EnumDataType(typeof(ConnectionMode))]
        public ConnectionMode Mode { get; init; }

        [Required]
        [StringLength(
            255,
            MinimumLength = 1,
            ErrorMessage = "AgentVersion is required.")]
        public string AgentVersion { get; init; } = string.Empty;
    }

}
