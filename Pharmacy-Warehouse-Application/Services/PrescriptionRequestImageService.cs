using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class PrescriptionRequestImageService : IPrescriptionRequestImageService
{
    private readonly ICurrentUserService _currentUser;
    private readonly IPrescriptionRequestRepository _requestRepository;
    private readonly ICancellableRepository<Pharmacy> _pharmacyRepository;
    private readonly IImageStorageService _imageStorage;

    public PrescriptionRequestImageService(
        ICurrentUserService currentUser,
        IPrescriptionRequestRepository requestRepository,
        ICancellableRepository<Pharmacy> pharmacyRepository,
        IImageStorageService imageStorage)
    {
        _currentUser = currentUser;
        _requestRepository = requestRepository;
        _pharmacyRepository = pharmacyRepository;
        _imageStorage = imageStorage;
    }

    public async Task<ServiceResult<StoredFileDto>> GetAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        if (requestId == Guid.Empty)
            return ServiceResult<StoredFileDto>.Failure("Request id is required.", StatusCodes.Status400BadRequest);

        if (!_currentUser.IsAuthenticated || _currentUser.UserId is not Guid userId || userId == Guid.Empty)
            return ServiceResult<StoredFileDto>.Failure("Authentication is required.", StatusCodes.Status401Unauthorized);

        var request = await _requestRepository.GetForImageAsync(requestId, cancellationToken);
        if (request is null)
            return ServiceResult<StoredFileDto>.Failure("Prescription request was not found.", StatusCodes.Status404NotFound);

        if (request.PatientId != userId)
        {
            var pharmacy = await _pharmacyRepository.GetByIdAsync(userId, cancellationToken);
            if (pharmacy is null)
                return ServiceResult<StoredFileDto>.Failure("Prescription request was not found.", StatusCodes.Status404NotFound);

            if (!pharmacy.CanOperate())
                return ServiceResult<StoredFileDto>.Failure("Your pharmacy must be active and approved to view requests.", StatusCodes.Status403Forbidden);

            if (!request.Recipients.Any(recipient => recipient.PharmacyId == pharmacy.Id))
                return ServiceResult<StoredFileDto>.Failure("This request was not broadcast to your pharmacy.", StatusCodes.Status403Forbidden);

            if (request.Status != PrescriptionRequestStatus.Open || request.IsExpired())
                return ServiceResult<StoredFileDto>.Failure("This request is no longer open.", StatusCodes.Status409Conflict);
        }

        if (string.IsNullOrWhiteSpace(request.PrescriptionImagePath))
            return ServiceResult<StoredFileDto>.Failure("This request has no prescription image.", StatusCodes.Status404NotFound);

        var file = await _imageStorage.OpenReadAsync(request.PrescriptionImagePath, cancellationToken);
        return file is null
            ? ServiceResult<StoredFileDto>.Failure("Prescription image was not found.", StatusCodes.Status404NotFound)
            : ServiceResult<StoredFileDto>.Success(file, "Prescription image retrieved successfully.");
    }
}
