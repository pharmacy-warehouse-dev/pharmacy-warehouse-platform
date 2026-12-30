using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Admin;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.Admin;

public interface IAdminService
{
    Task<ServiceResult<AdminSummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResponse<AuditLogItemDto>>> GetAuditLogsAsync(AuditLogQuery query, CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResponse<AdminAccountDto>>> GetAdminsAsync(AdminAccountListQuery query, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminAccountDetailsDto>> GetAdminDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminAccountDto>> CreateAdminAsync(CreateAdminDto dto, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminAccountDetailsDto>> ApproveAdminAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminAccountDetailsDto>> RejectAdminAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminAccountDetailsDto>> ChangeAdminRoleAsync(Guid id, ChangeAdminRoleDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminAccountStatusDto>> DeactivateAdminAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminAccountStatusDto>> ReactivateAdminAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<PagedResponse<AdminPharmacyListItemDto>>> GetPharmaciesAsync(AccountListQuery query, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminPharmacyDetailDto>> GetPharmacyDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminPharmacyDetailDto>> ApprovePharmacyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminPharmacyDetailDto>> RejectPharmacyAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminPharmacyStatusDto>> DeactivatePharmacyAsync(Guid id, ReasonRequestDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminPharmacyStatusDto>> ReactivatePharmacyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<AdminPharmacyDetailDto>> SetPharmacyCreditEligibilityAsync(Guid id, UpdateCreditEligibilityDto request, CancellationToken cancellationToken = default);
}
