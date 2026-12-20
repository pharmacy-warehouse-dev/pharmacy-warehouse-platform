using Pharmacy_Warehouse_Application.DTO.shared;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Patient.prescriptionrequest
{
    public sealed class PrescriptionRequestListQuery
    {
        public string? Status { get; init; }

        [Range(1, int.MaxValue, ErrorMessage = "PageNumber must be at least 1.")]
        public int PageNumber { get; init; } = 1;

        [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100.")]
        public int PageSize { get; init; } = 20;

    }

    public sealed class PrescriptionRequestPageDto
        : PagedResponse<PrescriptionRequestListItemDto>
    {
    }
}
