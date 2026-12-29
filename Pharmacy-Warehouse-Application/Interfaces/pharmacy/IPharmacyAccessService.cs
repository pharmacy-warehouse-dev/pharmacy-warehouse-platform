using Pharmacy_Warehouse_Application.Common;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy;

public interface IPharmacyAccessService
{
    Task<ServiceResult<PharmacyAccessContext>> GetCurrentAsync(bool requireOperating = false, CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyAccessContext>> GetCurrentPharmacyAdminAsync(bool requireOperating = true, CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyBranch>> EnsureBranchAccessAsync(PharmacyAccessContext access, Guid branchId, CancellationToken cancellationToken = default);
}
