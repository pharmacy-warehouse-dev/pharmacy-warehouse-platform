using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services
{
    public sealed class PharmacyPrescriptionRequestService : IPharmacyPrescriptionRequestService
    {
        private readonly ICurrentUserService _currentUser;
        private readonly IImageStorageService _imageStorage;
        private readonly ICancellableRepository<Pharmacy> _pharmacyRepository;
        private readonly IPrescriptionRequestRepository _requestRepository;
        private readonly ICancellableUnitOfWork _unitOfWork;

        public PharmacyPrescriptionRequestService(ICurrentUserService currentUser, IImageStorageService imageStorage, ICancellableRepository<Pharmacy> pharmacyRepository, IPrescriptionRequestRepository requestRepository, ICancellableUnitOfWork unitOfWork)
        {
            _currentUser = currentUser;
            _imageStorage = imageStorage;
            _pharmacyRepository = pharmacyRepository;
            _requestRepository = requestRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<ServiceResult<PharmacyRequestPageDto>> GetIncomingAsync(PharmacyRequestListQuery query, CancellationToken cancellationToken = default)
        {
            var pharmacyResult = await GetCurrentPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<PharmacyRequestPageDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            if (!pharmacyResult.Data!.CanOperate())
                return ServiceResult<PharmacyRequestPageDto>.Failure("Your pharmacy must be active and approved to view requests.", StatusCodes.Status403Forbidden);

            if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
                return ServiceResult<PharmacyRequestPageDto>.Failure("Page number and page size are invalid.", StatusCodes.Status400BadRequest);

            var page = await _requestRepository.GetIncomingRequestsAsync(pharmacyResult.Data.Id, query.PageNumber, query.PageSize, DateTime.UtcNow, cancellationToken);
            return ServiceResult<PharmacyRequestPageDto>.Success(page, "Incoming prescription requests retrieved successfully.");
        }

        public async Task<ServiceResult<PharmacyRequestDetailsDto>> GetDetailsAsync(Guid requestId, CancellationToken cancellationToken = default)
        {
            if (requestId == Guid.Empty)
                return ServiceResult<PharmacyRequestDetailsDto>.Failure("Request id is required.", StatusCodes.Status400BadRequest);

            var pharmacyResult = await GetCurrentPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<PharmacyRequestDetailsDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            if (!pharmacyResult.Data!.CanOperate())
                return ServiceResult<PharmacyRequestDetailsDto>.Failure("Your pharmacy must be active and approved to view requests.", StatusCodes.Status403Forbidden);

            var recipient = await _requestRepository.GetRecipientRequestAsync(requestId, pharmacyResult.Data.Id, cancellationToken);
            if (recipient is null)
                return ServiceResult<PharmacyRequestDetailsDto>.Failure("This request was not broadcast to your pharmacy.", StatusCodes.Status403Forbidden);

            var request = recipient.PrescriptionRequest;
            if (request.Status != PrescriptionRequestStatus.Open || request.IsExpired())
                return ServiceResult<PharmacyRequestDetailsDto>.Failure("This request is no longer open.", StatusCodes.Status409Conflict);

            recipient.MarkSeen();
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var details = new PharmacyRequestDetailsDto
            {
                Id = request.Id,
                Status = request.Status,
                CreatedAt = request.CreatedAt,
                ExpiresAt = request.GetExpirationTime(),
                DeliveredAt = recipient.DeliveredAt,
                SeenAt = recipient.SeenAt,
                PatientName = request.PatientName,
                PatientPhoneNumber = request.PatientPhoneNumber,
                PatientGovernorate = request.PatientGovernorate,
                PatientDistrict = request.PatientDistrict,
                PatientStreet = request.PatientStreet,
                PatientLandmark = request.PatientLandmark,
                PatientLatitude = request.PatientLatitude,
                PatientLongitude = request.PatientLongitude,
                WrittenNote = request.WrittenNote,
                PrescriptionImageUrl = request.PrescriptionImagePath is null ? null : $"/api/pharmacy/requests/{request.Id}/image"
            };

            return ServiceResult<PharmacyRequestDetailsDto>.Success(details, "Prescription request details retrieved successfully.");
        }

        public async Task<ServiceResult<StoredFileDto>> GetPrescriptionImageAsync(Guid requestId, CancellationToken cancellationToken = default)
        {
            if (requestId == Guid.Empty)
                return ServiceResult<StoredFileDto>.Failure("Request id is required.", StatusCodes.Status400BadRequest);

            var pharmacyResult = await GetCurrentPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<StoredFileDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            if (!pharmacyResult.Data!.CanOperate())
                return ServiceResult<StoredFileDto>.Failure("Your pharmacy must be active and approved to view requests.", StatusCodes.Status403Forbidden);

            var recipient = await _requestRepository.GetRecipientRequestAsync(requestId, pharmacyResult.Data.Id, cancellationToken);
            if (recipient is null)
                return ServiceResult<StoredFileDto>.Failure("This request was not broadcast to your pharmacy.", StatusCodes.Status403Forbidden);

            if (recipient.PrescriptionRequest.Status != PrescriptionRequestStatus.Open || recipient.PrescriptionRequest.IsExpired())
                return ServiceResult<StoredFileDto>.Failure("This request is no longer open.", StatusCodes.Status409Conflict);

            if (recipient.PrescriptionRequest.PrescriptionImagePath is null)
                return ServiceResult<StoredFileDto>.Failure("This request has no prescription image.", StatusCodes.Status404NotFound);

            var file = await _imageStorage.OpenReadAsync(recipient.PrescriptionRequest.PrescriptionImagePath, cancellationToken);
            return file is null
                ? ServiceResult<StoredFileDto>.Failure("Prescription image was not found.", StatusCodes.Status404NotFound)
                : ServiceResult<StoredFileDto>.Success(file, "Prescription image retrieved successfully.");
        }

        private async Task<ServiceResult<Pharmacy>> GetCurrentPharmacyAsync(CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid pharmacyId || pharmacyId == Guid.Empty)
                return ServiceResult<Pharmacy>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

            var pharmacy = await _pharmacyRepository.GetByIdAsync(pharmacyId, cancellationToken);
            return pharmacy is null
                ? ServiceResult<Pharmacy>.Failure("Pharmacy account was not found.", StatusCodes.Status404NotFound)
                : ServiceResult<Pharmacy>.Success(pharmacy, "Pharmacy found.");
        }
    }
}

