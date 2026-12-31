using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.DTO.Support;

namespace Pharmacy_Warehouse_Application.Interfaces.Admin;

public interface IAdminSupportTicketService
{
    Task<ServiceResult<PagedResponse<SupportTicketSummaryDto>>> GetTicketsAsync(SupportTicketListQuery query, CancellationToken cancellationToken = default);
    Task<ServiceResult<SupportTicketDetailDto>> ResolveTicketAsync(Guid ticketId, ResolveSupportTicketRequestDto? request, CancellationToken cancellationToken = default);
}
