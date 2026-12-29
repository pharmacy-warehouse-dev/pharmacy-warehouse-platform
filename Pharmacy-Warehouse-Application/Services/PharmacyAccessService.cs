using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class PharmacyAccessService : IPharmacyAccessService
{
    private readonly ICurrentUserService _currentUser;
    private readonly ICancellableRepository<Pharmacy> _pharmacyRepository;
    private readonly ICancellableRepository<PharmacyEmployee> _employeeRepository;
    private readonly ICancellableRepository<PharmacyBranch> _branchRepository;

    public PharmacyAccessService(ICurrentUserService currentUser, ICancellableRepository<Pharmacy> pharmacyRepository,
        ICancellableRepository<PharmacyEmployee> employeeRepository, ICancellableRepository<PharmacyBranch> branchRepository)
    {
        _currentUser = currentUser;
        _pharmacyRepository = pharmacyRepository;
        _employeeRepository = employeeRepository;
        _branchRepository = branchRepository;
    }

    public async Task<ServiceResult<PharmacyAccessContext>> GetCurrentAsync(bool requireOperating = false, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return ServiceResult<PharmacyAccessContext>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        if (_currentUser.MemberRole is not MemberRole role)
            return ServiceResult<PharmacyAccessContext>.Failure("Pharmacy role is required. Sign in again and try again.", StatusCodes.Status403Forbidden);

        PharmacyAccessContext access;
        if (role == MemberRole.PharmacyAdmin)
        {
            var pharmacy = await _pharmacyRepository.GetByIdAsync(userId, cancellationToken);
            if (pharmacy is null)
                return ServiceResult<PharmacyAccessContext>.Failure("Pharmacy account was not found.", StatusCodes.Status404NotFound);

            access = new PharmacyAccessContext(userId, role, pharmacy);
        }
        else
        {
            var employee = await _employeeRepository.GetByIdAsync(userId, cancellationToken);
            if (employee is null)
                return ServiceResult<PharmacyAccessContext>.Failure("Pharmacy employee account was not found.", StatusCodes.Status404NotFound);

            if (_currentUser.ParentPharmacyId != employee.ParentPharmacyId || _currentUser.BranchId != employee.BranchId)
                return ServiceResult<PharmacyAccessContext>.Failure("Pharmacy role changed. Refresh your access token and try again.", StatusCodes.Status401Unauthorized);

            var pharmacy = await _pharmacyRepository.GetByIdAsync(employee.ParentPharmacyId, cancellationToken);
            if (pharmacy is null)
                return ServiceResult<PharmacyAccessContext>.Failure("Parent pharmacy account was not found.", StatusCodes.Status404NotFound);

            var branch = await _branchRepository.FirstOrDefaultAsync(candidate => candidate.Id == employee.BranchId && candidate.ParentPharmacyId == pharmacy.Id, cancellationToken);
            if (branch is null)
                return ServiceResult<PharmacyAccessContext>.Failure("Pharmacy branch was not found.", StatusCodes.Status404NotFound);

            access = new PharmacyAccessContext(userId, role, pharmacy, employee, branch);
        }

        if (requireOperating && !access.CanOperate)
        {
            var message = access.IsBranchEmployee && access.Pharmacy.CanOperate()
                ? "Your branch must be active and approved to access this resource."
                : "Your pharmacy must be active and approved to access this resource.";
            return ServiceResult<PharmacyAccessContext>.Failure(message, StatusCodes.Status403Forbidden);
        }

        return ServiceResult<PharmacyAccessContext>.Success(access, "Pharmacy access resolved.");
    }

    public async Task<ServiceResult<PharmacyAccessContext>> GetCurrentPharmacyAdminAsync(bool requireOperating = true, CancellationToken cancellationToken = default)
    {
        var accessResult = await GetCurrentAsync(requireOperating, cancellationToken);
        if (!accessResult.Succeeded)
            return accessResult;

        return accessResult.Data!.IsPharmacyAdmin
            ? accessResult
            : ServiceResult<PharmacyAccessContext>.Failure("Only the pharmacy admin can perform this action.", StatusCodes.Status403Forbidden);
    }

    public async Task<ServiceResult<PharmacyBranch>> EnsureBranchAccessAsync(PharmacyAccessContext access, Guid branchId, CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty)
            return ServiceResult<PharmacyBranch>.Failure("Branch id is required.", StatusCodes.Status400BadRequest);

        if (access.IsBranchEmployee && access.Branch?.Id != branchId)
            return ServiceResult<PharmacyBranch>.Failure("Pharmacy branch was not found.", StatusCodes.Status404NotFound);

        var branch = access.IsBranchEmployee
            ? access.Branch
            : await _branchRepository.FirstOrDefaultAsync(candidate => candidate.Id == branchId && candidate.ParentPharmacyId == access.Pharmacy.Id, cancellationToken);

        return branch is null
            ? ServiceResult<PharmacyBranch>.Failure("Pharmacy branch was not found.", StatusCodes.Status404NotFound)
            : ServiceResult<PharmacyBranch>.Success(branch, "Pharmacy branch access granted.");
    }
}
