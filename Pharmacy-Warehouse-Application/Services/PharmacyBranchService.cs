using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.pharmacy;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services
{
    public sealed class PharmacyBranchService : IPharmacyBranchService
    {
        private readonly ICurrentUserService _currentUser;
        private readonly ICancellableRepository<Pharmacy> _pharmacyRepository;
        private readonly ICancellableRepository<PharmacyBranch> _branchRepository;
        private readonly ICancellableRepository<PharmacyEmployee> _employeeRepository;
        private readonly IRefreshTokenRepository _refreshTokens;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public PharmacyBranchService(ICurrentUserService currentUser, ICancellableRepository<Pharmacy> pharmacyRepository,
            ICancellableRepository<PharmacyBranch> branchRepository, ICancellableRepository<PharmacyEmployee> employeeRepository,
            IRefreshTokenRepository refreshTokens, ICancellableUnitOfWork unitOfWork)
        {
            _currentUser = currentUser;
            _pharmacyRepository = pharmacyRepository;
            _branchRepository = branchRepository;
            _employeeRepository = employeeRepository;
            _refreshTokens = refreshTokens;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<PharmacyBranchDto>> CreateBranchAsync(PharmacyProfileDto request, CancellationToken cancellationToken = default)
        {
            var validationMessage = ValidateProfile(request);
            if (validationMessage is not null)
                return ServiceResult<PharmacyBranchDto>.Failure(validationMessage, StatusCodes.Status400BadRequest);

            var pharmacyResult = await GetCurrentOperatingPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<PharmacyBranchDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            try
            {
                var branch = new PharmacyBranch(pharmacyResult.Data!.Id, request.Name, request.OwnerPhone, request.PurchasingManagerPhone,
                    request.WhatsappPhone, request.Governorate, request.DistrictOrMarkaz, request.Street, request.LicensePhoto,
                    request.Location.Latitude!.Value, request.Location.Longitude!.Value);
                await _branchRepository.AddAsync(branch, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<PharmacyBranchDto>.Success(MapBranch(branch), "Pharmacy branch created successfully.", StatusCodes.Status201Created);
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<PharmacyBranchDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<PharmacyBranchDto>.Failure("The branch could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
            }
        }

        public async Task<ServiceResult<IReadOnlyList<PharmacyBranchDto>>> GetBranchesAsync(CancellationToken cancellationToken = default)
        {
            var pharmacyResult = await GetCurrentOperatingPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<IReadOnlyList<PharmacyBranchDto>>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            var branchesQuery = _branchRepository.Query()
                .Where(branch => branch.ParentPharmacyId == pharmacyResult.Data!.Id)
                .OrderByDescending(branch => branch.CreatedAt)
                .ThenByDescending(branch => branch.Id);
            var branches = await _branchRepository.ToListAsync(branchesQuery, cancellationToken);
            var items = branches.Select(MapBranch).ToList();
            return ServiceResult<IReadOnlyList<PharmacyBranchDto>>.Success(items, "Pharmacy branches retrieved successfully.");
        }

        public async Task<ServiceResult<PharmacyBranchDto>> UpdateBranchAsync(Guid branchId, PharmacyProfileDto request, CancellationToken cancellationToken = default)
        {
            if (branchId == Guid.Empty)
                return ServiceResult<PharmacyBranchDto>.Failure("Branch id is required.", StatusCodes.Status400BadRequest);

            var validationMessage = ValidateProfile(request);
            if (validationMessage is not null)
                return ServiceResult<PharmacyBranchDto>.Failure(validationMessage, StatusCodes.Status400BadRequest);

            var pharmacyResult = await GetCurrentOperatingPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<PharmacyBranchDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            var branch = await GetOwnedBranchAsync(branchId, pharmacyResult.Data!.Id, cancellationToken);
            if (branch is null)
                return ServiceResult<PharmacyBranchDto>.Failure("Pharmacy branch was not found.", StatusCodes.Status404NotFound);

            var latitude = request.Location.Latitude!.Value;
            var longitude = request.Location.Longitude!.Value;
            var locationChanged = branch.LocationPin.Y != latitude || branch.LocationPin.X != longitude;
            if (locationChanged && branch.ApprovalStatus == ApprovalState.Approved && !branch.IsActive)
                return ServiceResult<PharmacyBranchDto>.Failure(
                    "A deactivated branch cannot be resubmitted by changing its location. Contact an administrator to reactivate it.",
                    StatusCodes.Status409Conflict);

            try
            {
                branch.UpdateRegistrationData(request.Name, request.OwnerPhone, request.PurchasingManagerPhone, request.WhatsappPhone,
                    request.Governorate, request.DistrictOrMarkaz, request.Street, request.LicensePhoto, latitude, longitude);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<PharmacyBranchDto>.Success(MapBranch(branch), "Pharmacy branch updated successfully.");
            }
            catch (ArgumentException exception)
            {
                return ServiceResult<PharmacyBranchDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<PharmacyBranchDto>.Failure("The branch could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
            }
        }

        public async Task<ServiceResult<PharmacyBranchDto>> DeactivateBranchAsync(Guid branchId, ReasonRequestDto request, CancellationToken cancellationToken = default)
        {
            if (branchId == Guid.Empty)
                return ServiceResult<PharmacyBranchDto>.Failure("Branch id is required.", StatusCodes.Status400BadRequest);

            var reason = request?.Reason?.Trim();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            {
                var errors = new Dictionary<string, string[]> { ["reason"] = ["Reason is required and must not exceed 1000 characters."] };
                return ServiceResult<PharmacyBranchDto>.Failure("Validation failed.", StatusCodes.Status400BadRequest, errors);
            }

            var pharmacyResult = await GetCurrentOperatingPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<PharmacyBranchDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            var branch = await GetOwnedBranchAsync(branchId, pharmacyResult.Data!.Id, cancellationToken);
            if (branch is null)
                return ServiceResult<PharmacyBranchDto>.Failure("Pharmacy branch was not found.", StatusCodes.Status404NotFound);

            try
            {
                branch.Deactivate(reason);
                var employeesQuery = _employeeRepository.Query()
                    .Where(employee => employee.BranchId == branch.Id && employee.IsActiveUser);
                var employees = await _employeeRepository.ToListAsync(employeesQuery, cancellationToken);
                foreach (var employee in employees)
                {
                    employee.Deactivate(reason);
                    await _refreshTokens.RevokeAllForUserAsync(employee.Id, cancellationToken);
                }

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                return ServiceResult<PharmacyBranchDto>.Success(MapBranch(branch), "Pharmacy branch deactivated successfully.");
            }
            catch (InvalidOperationException exception)
            {
                return ServiceResult<PharmacyBranchDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<PharmacyBranchDto>.Failure("The branch could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
            }
        }

        private async Task<ServiceResult<Pharmacy>> GetCurrentOperatingPharmacyAsync(CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid pharmacyId || pharmacyId == Guid.Empty)
                return ServiceResult<Pharmacy>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

            var pharmacy = await _pharmacyRepository.GetByIdAsync(pharmacyId, cancellationToken);
            if (pharmacy is null)
                return ServiceResult<Pharmacy>.Failure("Pharmacy account was not found.", StatusCodes.Status404NotFound);

            if (!pharmacy.CanOperate())
                return ServiceResult<Pharmacy>.Failure("Your pharmacy must be active and approved to manage branches.", StatusCodes.Status403Forbidden);

            return ServiceResult<Pharmacy>.Success(pharmacy, "Pharmacy found.");
        }

        private Task<PharmacyBranch?> GetOwnedBranchAsync(Guid branchId, Guid pharmacyId, CancellationToken cancellationToken) =>
            _branchRepository.FirstOrDefaultAsync(branch => branch.Id == branchId && branch.ParentPharmacyId == pharmacyId, cancellationToken);

        private static string? ValidateProfile(PharmacyProfileDto request)
        {
            if (request is null)
                return "Branch data is required.";

            if (request.Location?.Latitude is not double latitude || !double.IsFinite(latitude) || latitude is < -90 or > 90)
                return "Branch latitude must be between -90 and 90.";

            if (request.Location.Longitude is not double longitude || !double.IsFinite(longitude) || longitude is < -180 or > 180)
                return "Branch longitude must be between -180 and 180.";

            return null;
        }

        private static PharmacyBranchDto MapBranch(PharmacyBranch branch) =>
            new()
            {
                Id = branch.Id,
                ParentPharmacyId = branch.ParentPharmacyId,
                Name = branch.Name,
                OwnerPhone = branch.OwnerPhone,
                PurchasingManagerPhone = branch.PurchasingManagerPhone,
                WhatsappPhone = branch.WhatsappPhone,
                Governorate = branch.Governorate,
                DistrictOrMarkaz = branch.DistrictOrMarkaz,
                Street = branch.Street,
                LicensePhoto = branch.LicensePhoto,
                Location = new GeoPointDto { Latitude = branch.LocationPin.Y, Longitude = branch.LocationPin.X },
                ApprovalStatus = branch.ApprovalStatus,
                IsActive = branch.IsActive,
                ReviewedByAdminId = branch.ReviewedByAdminId,
                ReviewedAt = branch.ReviewedAt,
                RejectionReason = branch.RejectionReason,
                DeactivationReason = branch.DeactivationReason,
                CreatedAt = branch.CreatedAt,
                UpdatedAt = branch.UpdatedAt ?? branch.CreatedAt
            };
    }
}
