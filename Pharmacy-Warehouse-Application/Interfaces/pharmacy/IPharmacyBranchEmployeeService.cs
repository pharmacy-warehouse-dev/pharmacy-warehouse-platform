using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy;

public interface IPharmacyBranchEmployeeService
{
    Task<ServiceResult<PharmacyEmployeeDto>> CreateEmployeeAsync(Guid branchId, UserRequestDto request, CancellationToken cancellationToken = default);
    Task<ServiceResult<IReadOnlyList<PharmacyEmployeeDto>>> GetEmployeesAsync(Guid branchId, CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyEmployeeDto>> DeactivateEmployeeAsync(Guid employeeId, ReasonRequestDto request, CancellationToken cancellationToken = default);
}
