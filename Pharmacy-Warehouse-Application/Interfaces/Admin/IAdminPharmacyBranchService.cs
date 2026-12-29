using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.Admin;

public interface IAdminPharmacyBranchService
{
    Task<ServiceResult<PagedResponse<AdminPharmacyBranchListItemDto>>> GetBranchesAsync(AccountListQuery query, CancellationToken cancellationToken = default);
    Task<ServiceResult<AdminPharmacyBranchDetailsDto>> GetBranchDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ServiceResult<AdminPharmacyBranchDetailsDto>> ApproveBranchAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ServiceResult<AdminPharmacyBranchDetailsDto>> RejectBranchAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default);
}
