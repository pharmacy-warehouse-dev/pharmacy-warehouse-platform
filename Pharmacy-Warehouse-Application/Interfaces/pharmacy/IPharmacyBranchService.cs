using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy;

public interface IPharmacyBranchService
{
    Task<ServiceResult<PharmacyBranchDto>> CreateBranchAsync(PharmacyProfileDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<IReadOnlyList<PharmacyBranchDto>>> GetBranchesAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyBranchDto>> UpdateBranchAsync(Guid branchId, PharmacyProfileDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyBranchDto>> DeactivateBranchAsync(Guid branchId, DeactivatePharmacyBranchDto request, CancellationToken cancellationToken = default);
}
