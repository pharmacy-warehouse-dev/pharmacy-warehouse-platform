using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Support;

namespace Pharmacy_Warehouse_Application.Interfaces.support;

public interface ISupportTicketService
{
    Task<ServiceResult<SupportTicketDetailDto>> CreateTicketAsync(CreateSupportTicketRequestDto? request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PagedResponse<SupportTicketSummaryDto>>> GetMyTicketsAsync(SupportTicketListQuery query, CancellationToken cancellationToken = default);
}
