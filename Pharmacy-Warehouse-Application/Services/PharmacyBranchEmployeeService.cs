using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Auth;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Enums;
using Pharmacy_Warehouse_Application.Interfaces.Authentication;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class PharmacyBranchEmployeeService : IPharmacyBranchEmployeeService
{
    private readonly IPharmacyAccessService _pharmacyAccess;
    private readonly ICancellableRepository<PharmacyEmployee> _employeeRepository;
    private readonly IIdentityUserService _identityUsers;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly ICancellableUnitOfWork _unitOfWork;

    public PharmacyBranchEmployeeService(IPharmacyAccessService pharmacyAccess, ICancellableRepository<PharmacyEmployee> employeeRepository,
        IIdentityUserService identityUsers, IRefreshTokenRepository refreshTokens, ICancellableUnitOfWork unitOfWork)
    {
        _pharmacyAccess = pharmacyAccess;
        _employeeRepository = employeeRepository;
        _identityUsers = identityUsers;
        _refreshTokens = refreshTokens;
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<PharmacyEmployeeDto>> CreateEmployeeAsync(Guid branchId, UserRequestDto request, CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty)
            return ServiceResult<PharmacyEmployeeDto>.Failure("Branch id is required.", StatusCodes.Status400BadRequest);

        var validationErrors = ValidateUserRequest(request);
        if (validationErrors.Count > 0)
            return ServiceResult<PharmacyEmployeeDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, validationErrors);

        var pharmacyResult = await _pharmacyAccess.GetCurrentPharmacyAdminAsync(cancellationToken: cancellationToken);
        if (!pharmacyResult.Succeeded)
            return ServiceResult<PharmacyEmployeeDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

        var branchResult = await _pharmacyAccess.EnsureBranchAccessAsync(pharmacyResult.Data!, branchId, cancellationToken);
        if (!branchResult.Succeeded)
            return ServiceResult<PharmacyEmployeeDto>.Failure(branchResult.Message, branchResult.StatusCode, branchResult.Errors);

        var branch = branchResult.Data!;

        if (!branch.CanOperate())
            return ServiceResult<PharmacyEmployeeDto>.Failure("Employees can be created only for an approved and active branch.", StatusCodes.Status409Conflict);

        PharmacyEmployee employee;
        try
        {
            employee = new PharmacyEmployee(pharmacyResult.Data!.Pharmacy.Id, branch.Id, request.Email!, request.PhoneNumber, request.FirstName, request.LastName);
        }
        catch (ArgumentException exception)
        {
            return ServiceResult<PharmacyEmployeeDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
        }

        var creation = await _identityUsers.CreateAsync(employee, request.Password);
        if (!creation.Succeeded)
        {
            var (message, statusCode) = creation.Failure switch
            {
                IdentityUserOperationFailure.DuplicateEmail => ("Email is already in use.", StatusCodes.Status409Conflict),
                IdentityUserOperationFailure.DuplicatePhone => ("Phone number is already in use.", StatusCodes.Status409Conflict),
                _ => ("Pharmacy employee validation failed.", StatusCodes.Status400BadRequest)
            };
            return ServiceResult<PharmacyEmployeeDto>.Failure(message, statusCode, creation.Errors);
        }

        return ServiceResult<PharmacyEmployeeDto>.Success(MapEmployee(employee), "Pharmacy branch employee created successfully.", StatusCodes.Status201Created);
    }

    public async Task<ServiceResult<IReadOnlyList<PharmacyEmployeeDto>>> GetEmployeesAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty)
            return ServiceResult<IReadOnlyList<PharmacyEmployeeDto>>.Failure("Branch id is required.", StatusCodes.Status400BadRequest);

        var pharmacyResult = await _pharmacyAccess.GetCurrentPharmacyAdminAsync(cancellationToken: cancellationToken);
        if (!pharmacyResult.Succeeded)
            return ServiceResult<IReadOnlyList<PharmacyEmployeeDto>>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

        var branchResult = await _pharmacyAccess.EnsureBranchAccessAsync(pharmacyResult.Data!, branchId, cancellationToken);
        if (!branchResult.Succeeded)
            return ServiceResult<IReadOnlyList<PharmacyEmployeeDto>>.Failure(branchResult.Message, branchResult.StatusCode, branchResult.Errors);

        var branch = branchResult.Data!;

        var employeesQuery = _employeeRepository.Query()
            .Where(employee => employee.ParentPharmacyId == pharmacyResult.Data!.Pharmacy.Id && employee.BranchId == branch.Id)
            .OrderByDescending(employee => employee.CreatedAt)
            .ThenByDescending(employee => employee.Id);
        var employees = await _employeeRepository.ToListAsync(employeesQuery, cancellationToken);
        var items = employees.Select(MapEmployee).ToList();

        return ServiceResult<IReadOnlyList<PharmacyEmployeeDto>>.Success(items, "Pharmacy branch employees retrieved successfully.");
    }

    public async Task<ServiceResult<PharmacyEmployeeDto>> DeactivateEmployeeAsync(Guid employeeId, ReasonRequestDto request, CancellationToken cancellationToken = default)
    {
        if (employeeId == Guid.Empty)
            return ServiceResult<PharmacyEmployeeDto>.Failure("Employee id is required.", StatusCodes.Status400BadRequest);

        var reason = request?.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
        {
            var errors = new Dictionary<string, string[]> { ["reason"] = ["Reason is required and must not exceed 1000 characters."] };
            return ServiceResult<PharmacyEmployeeDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
        }

        var pharmacyResult = await _pharmacyAccess.GetCurrentPharmacyAdminAsync(cancellationToken: cancellationToken);
        if (!pharmacyResult.Succeeded)
            return ServiceResult<PharmacyEmployeeDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

        var employee = await _employeeRepository.FirstOrDefaultAsync(candidate => candidate.Id == employeeId && candidate.ParentPharmacyId == pharmacyResult.Data!.Pharmacy.Id, cancellationToken);
        if (employee is null)
            return ServiceResult<PharmacyEmployeeDto>.Failure("Pharmacy branch employee was not found.", StatusCodes.Status404NotFound);

        try
        {
            employee.Deactivate(reason);
            await _refreshTokens.RevokeAllForUserAsync(employee.Id, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return ServiceResult<PharmacyEmployeeDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResult<PharmacyEmployeeDto>.Failure("The employee could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
        }

        return ServiceResult<PharmacyEmployeeDto>.Success(MapEmployee(employee), "Pharmacy branch employee deactivated successfully.");
    }

    private static Dictionary<string, string[]> ValidateUserRequest(UserRequestDto request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request is null)
        {
            errors["user"] = ["Employee account data is required."];
            return errors;
        }

        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Trim().Length > 256)
            errors["email"] = ["Email is required and must not exceed 256 characters."];

        if (string.IsNullOrWhiteSpace(request.PhoneNumber) || request.PhoneNumber.Trim().Length > 32)
            errors["phoneNumber"] = ["Phone number is required and must not exceed 32 characters."];

        if (string.IsNullOrWhiteSpace(request.FirstName) || request.FirstName.Trim().Length > 100)
            errors["firstName"] = ["First name is required and must not exceed 100 characters."];

        if (string.IsNullOrWhiteSpace(request.LastName) || request.LastName.Trim().Length > 100)
            errors["lastName"] = ["Last name is required and must not exceed 100 characters."];

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            errors["password"] = ["Password must be at least 8 characters."];

        if (string.IsNullOrWhiteSpace(request.ConfirmPassword) || request.ConfirmPassword != request.Password)
            errors["confirmPassword"] = ["Passwords do not match."];

        return errors;
    }

    private static PharmacyEmployeeDto MapEmployee(PharmacyEmployee employee) =>
        new()
        {
            Id = employee.Id,
            ParentPharmacyId = employee.ParentPharmacyId,
            BranchId = employee.BranchId,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            Email = employee.Email!,
            PhoneNumber = employee.PhoneNumber!,
            ApprovalStatus = employee.ApprovalStatus,
            IsActiveUser = employee.IsActiveUser,
            DeactivationReason = employee.DeactivationReason,
            CreatedAt = employee.CreatedAt,
            UpdatedAt = employee.UpdatedAt
        };
}
