using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy;

public interface IPharmacyBranchService
{
    Task<ServiceResult<PharmacyBranchDto>> CreateBranchAsync(PharmacyProfileDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<IReadOnlyList<PharmacyBranchDto>>> GetBranchesAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyBranchDto>> UpdateBranchAsync(Guid branchId, PharmacyProfileDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyBranchDto>> DeactivateBranchAsync(Guid branchId, ReasonRequestDto request, CancellationToken cancellationToken = default);
}
