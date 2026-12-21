using Microsoft.AspNetCore.Http;
using Pharmacy_Warehouse_Application.Common;
using Microsoft.Extensions.Logging;
using Pharmacy_Warehouse_Application.DTO.Patient.prescription;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Services
{
    

        public class PrescriptionRequestService
            : IPrescriptionRequestService
        {
            private const int MaxWrittenNoteLength = 4000;
            private const double PharmacyRadiusKilometers = 10;

            private readonly ICurrentUserService _currentUser;
            private readonly IImageStorageService _imageStorage;
            private readonly IPrescriptionRequestRepository _repository;
            private readonly ICancellableRepository<Patient> _patientRepository;
            private readonly ICancellableRepository<Notification> _notificationRepository;
            private readonly ICancellableUnitOfWork _unitOfWork;
            private readonly ILogger<PrescriptionRequestService> _logger;

            public PrescriptionRequestService(
                ICurrentUserService currentUser,
                IImageStorageService imageStorage,
                IPrescriptionRequestRepository repository,
                ICancellableRepository<Notification> notificationRepository,
                ICancellableRepository<Patient> patientRepository,
                ICancellableUnitOfWork unitOfWork,
                ILogger<PrescriptionRequestService> logger)
            {
                _currentUser = currentUser;
                _imageStorage = imageStorage;
                _notificationRepository = notificationRepository;
                _repository = repository;
                _patientRepository = patientRepository;
                _unitOfWork = unitOfWork;
                _logger = logger;
            }

            public async Task<ServiceResult<PrescriptionRequestCreatedDto>>
                CreateAsync(
                    CreatePrescriptionRequestDto request,
                    CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(request);

                if (!_currentUser.IsAuthenticated ||
                    !_currentUser.UserId.HasValue)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        "Authentication is required.",
                        StatusCodes.Status401Unauthorized);
                }

                var patientId = _currentUser.UserId.Value;

                var patient =
                    await _patientRepository.FirstOrDefaultAsync(
                        x => x.Id == patientId);

                if (patient is null)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        "Patient was not found.",
                        StatusCodes.Status404NotFound);
                }

                var writtenNote =
                    string.IsNullOrWhiteSpace(request.WrittenNote)
                        ? null
                        : request.WrittenNote.Trim();

                if (request.PrescriptionImage is null &&
                    writtenNote is null)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        "Prescription image or written note is required.",
                        StatusCodes.Status400BadRequest);
                }

                if (writtenNote is not null &&
                    writtenNote.Length > MaxWrittenNoteLength)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        "Written note cannot exceed 4000 characters.",
                        StatusCodes.Status400BadRequest);
                }

                string? storageKey = null;

                try
                {
                    if (request.PrescriptionImage is not null)
                    {
                        storageKey =
                            await _imageStorage.UploadPrescriptionAsync(
                                request.PrescriptionImage,
                                cancellationToken);
                    }

                    var createdAt = DateTime.UtcNow;

                    var prescriptionRequest = PrescriptionRequest.Create(patient, storageKey, writtenNote, createdAt);

                    await _unitOfWork.ExecuteInTransactionAsync(async transactionCancellationToken =>
                    {
                        var candidates = await _repository.GetOperationalPharmaciesInGovernorateAsync(patient.Governorate, transactionCancellationToken);
                        var eligiblePharmacies = candidates
                            .Where(pharmacy => pharmacy.CanOperate())
                            .Where(pharmacy => GetDistanceKilometers(patient.GpsLocation.Y, patient.GpsLocation.X, pharmacy.LocationPin.Y, pharmacy.LocationPin.X) <= PharmacyRadiusKilometers)
                            .ToList();

                        var deliveredAt = new DateTimeOffset(createdAt, TimeSpan.Zero);
                        foreach (var pharmacy in eligiblePharmacies)
                            prescriptionRequest.AddRecipient(pharmacy.Id, deliveredAt);

                        await _repository.AddAsync(prescriptionRequest, transactionCancellationToken);
                        await _unitOfWork.SaveChangesAsync(transactionCancellationToken);
                    }, cancellationToken);

                    var response =
                        new PrescriptionRequestCreatedDto
                        {
                            Id = prescriptionRequest.Id,
                            Status = prescriptionRequest.Status,
                            CreatedAt = prescriptionRequest.CreatedAt,
                            ExpiredAt = prescriptionRequest.ExpiredAt,
                            ExpiresAt = prescriptionRequest.GetExpirationTime()
                        };

                    return ServiceResult<PrescriptionRequestCreatedDto>.Success(
                        response,
                        "Prescription request created successfully.",
                        StatusCodes.Status201Created);
                }
                catch (InvalidDataException exception)
                {
                    if (storageKey is not null)
                    {
                        await _imageStorage.DeleteAsync(
                            storageKey,
                            CancellationToken.None);
                    }

                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        exception.Message,
                        StatusCodes.Status400BadRequest);
                }
                catch (ArgumentException exception)
                {
                    if (storageKey is not null)
                    {
                        await _imageStorage.DeleteAsync(
                            storageKey,
                            CancellationToken.None);
                    }

                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        exception.Message,
                        StatusCodes.Status400BadRequest);
                }
                catch
                {
                    if (storageKey is not null)
                    {
                        await _imageStorage.DeleteAsync(
                            storageKey,
                            CancellationToken.None);
                    }

                    throw;
                }
            }
            public async Task<ServiceResult<PrescriptionRequestUpdatedDto>> UpdateAsync(Guid requestId, UpdatePrescriptionRequestDto request, CancellationToken cancellationToken = default)
            {
                if (requestId == Guid.Empty)
                    return ServiceResult<PrescriptionRequestUpdatedDto>.Failure("Request id is required.", StatusCodes.Status400BadRequest);

                var patientResult = await GetCurrentPatientIdAsync(cancellationToken);
                if (!patientResult.Succeeded)
                    return ServiceResult<PrescriptionRequestUpdatedDto>.Failure(patientResult.Message, patientResult.StatusCode, patientResult.Errors);

                var writtenNote = string.IsNullOrWhiteSpace(request.WrittenNote) ? null : request.WrittenNote.Trim();
                if (writtenNote?.Length > MaxWrittenNoteLength)
                    return ServiceResult<PrescriptionRequestUpdatedDto>.Failure("Written note cannot exceed 4000 characters.", StatusCodes.Status400BadRequest);

                if (request.PrescriptionImage is null && writtenNote is null)
                    return ServiceResult<PrescriptionRequestUpdatedDto>.Failure("Prescription image or written note is required.", StatusCodes.Status400BadRequest);

                var prescriptionRequest = await _repository.GetForPatientEditAsync(requestId, patientResult.Data!.Value, cancellationToken);
                if (prescriptionRequest is null)
                    return ServiceResult<PrescriptionRequestUpdatedDto>.Failure("Prescription request was not found.", StatusCodes.Status404NotFound);

                if (prescriptionRequest.Status != PrescriptionRequestStatus.Open || prescriptionRequest.IsExpired() || prescriptionRequest.Responses.Count != 0)
                    return ServiceResult<PrescriptionRequestUpdatedDto>.Failure("Only open, unexpired requests without pharmacy offers can be edited.", StatusCodes.Status409Conflict);

                string? newStorageKey = null;
                try
                {
                    if (request.PrescriptionImage is not null)
                        newStorageKey = await _imageStorage.UploadPrescriptionAsync(request.PrescriptionImage, cancellationToken);
                }
                catch (InvalidDataException exception)
                {
                    return ServiceResult<PrescriptionRequestUpdatedDto>.Failure(exception.Message, StatusCodes.Status400BadRequest);
                }

                var oldStorageKey = prescriptionRequest.PrescriptionImagePath;
                try
                {
                    prescriptionRequest.UpdateContent(newStorageKey, writtenNote);
                    await _unitOfWork.SaveChangesAsync(cancellationToken);
                }
                catch
                {
                    if (newStorageKey is not null)
                        await _imageStorage.DeleteAsync(newStorageKey, CancellationToken.None);
                    throw;
                }

                if (oldStorageKey is not null)
                {
                    try
                    {
                        await _imageStorage.DeleteAsync(oldStorageKey, CancellationToken.None);
                    }
                    catch (Exception exception)
                    {
                        _logger.LogWarning(exception, "Updated prescription request {RequestId} but could not remove its previous image.", requestId);
                    }
                }

                return ServiceResult<PrescriptionRequestUpdatedDto>.Success(new PrescriptionRequestUpdatedDto
                {
                    Id = prescriptionRequest.Id,
                    Status = prescriptionRequest.Status,
                    CreatedAt = prescriptionRequest.CreatedAt,
                    UpdatedAt = prescriptionRequest.UpdatedAt,
                    ExpiresAt = prescriptionRequest.GetExpirationTime()
                }, "Prescription request updated successfully.");
            }

            private static double GetDistanceKilometers(double latitude1, double longitude1, double latitude2, double longitude2)
            {
                const double earthRadiusKilometers = 6371.0088;
                var latitudeDelta = DegreesToRadians(latitude2 - latitude1);
                var longitudeDelta = DegreesToRadians(longitude2 - longitude1);
                var a = Math.Pow(Math.Sin(latitudeDelta / 2), 2) +
                        Math.Cos(DegreesToRadians(latitude1)) *
                        Math.Cos(DegreesToRadians(latitude2)) *
                        Math.Pow(Math.Sin(longitudeDelta / 2), 2);

                return earthRadiusKilometers * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            }

            private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;

            public async Task<ServiceResult<PrescriptionRequestPageDto>>
             GetMineAsync(
            PrescriptionRequestListQuery query,
            CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(query);

                var patientResult =
                    await GetCurrentPatientIdAsync(cancellationToken);

                if (!patientResult.Succeeded)
                {
                    return ServiceResult<PrescriptionRequestPageDto>.Failure(
                        patientResult.Message,
                        patientResult.StatusCode,
                        patientResult.Errors);
                }



                PrescriptionRequestStatus? status = null;

                if (!string.IsNullOrWhiteSpace(query.Status))
                {
                    if (!Enum.TryParse<PrescriptionRequestStatus>(
                            query.Status,
                            true,
                            out var parsedStatus) ||
                        !Enum.IsDefined(parsedStatus))
                    {
                        return ServiceResult<PrescriptionRequestPageDto>.Failure(
                            "Invalid prescription request status.",
                            StatusCodes.Status400BadRequest);
                    }

                    status = parsedStatus;
                }

                var page =
                    await _repository.GetByPatientIdAsync(
                        patientResult.Data!.Value,
                        status,
                        query.PageNumber,
                        query.PageSize,
                        cancellationToken);

                return ServiceResult<PrescriptionRequestPageDto>.Success(
                    page,
                    "Prescription requests retrieved successfully.",
                    StatusCodes.Status200OK);
            }
            public async Task<ServiceResult<PrescriptionRequestDetailsDto>>
                GetDetailsAsync(
                    Guid requestId,
                    CancellationToken cancellationToken = default)
            {
                if (requestId == Guid.Empty)
                {
                    return ServiceResult<PrescriptionRequestDetailsDto>.Failure(
                        "Request id is required.",
                        StatusCodes.Status400BadRequest);
                }

                var patientResult =
                    await GetCurrentPatientIdAsync(cancellationToken);

                if (!patientResult.Succeeded)
                {
                    return ServiceResult<PrescriptionRequestDetailsDto>.Failure(
                        patientResult.Message,
                        patientResult.StatusCode,
                        patientResult.Errors);
                }

                var rows =
                    await _repository.GetDetailsRowsAsync(
                        requestId,
                        patientResult.Data!.Value,
                        cancellationToken);

                if (rows.Count == 0)
                {
                    return ServiceResult<PrescriptionRequestDetailsDto>.Failure(
                        "Prescription request was not found.",
                        StatusCodes.Status404NotFound);
                }

                var details =
                    MapDetails(rows);

                return ServiceResult<PrescriptionRequestDetailsDto>.Success(
                    details,
                    "Prescription request details retrieved successfully.",
                    StatusCodes.Status200OK);
            }

            public async Task<ServiceResult<IReadOnlyList<OfferDto>>> GetOffersAsync(Guid requestId, CancellationToken cancellationToken = default)
            {
                if (requestId == Guid.Empty)
                    return ServiceResult<IReadOnlyList<OfferDto>>.Failure("Request id is required.", StatusCodes.Status400BadRequest);

                var patientResult = await GetCurrentPatientIdAsync(cancellationToken);
                if (!patientResult.Succeeded)
                    return ServiceResult<IReadOnlyList<OfferDto>>.Failure(patientResult.Message, patientResult.StatusCode, patientResult.Errors);

                var request = await _repository.GetOffersForPatientAsync(requestId, patientResult.Data!.Value, cancellationToken);
                if (request is null)
                    return ServiceResult<IReadOnlyList<OfferDto>>.Failure("Prescription request was not found.", StatusCodes.Status404NotFound);

                var offers = request.Responses
                    .OrderByDescending(response => response.CreatedAt)
                    .Select(MapOffer)
                    .ToList();

                return ServiceResult<IReadOnlyList<OfferDto>>.Success(offers, "Prescription request offers retrieved successfully.");
            }

            public async Task<ServiceResult<PrescriptionRequestCreatedDto>> CancelAsync(
               Guid requestId,
               CancellationToken cancellationToken = default)
            {
                if (requestId == Guid.Empty)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        "Request id is required.",
                        StatusCodes.Status400BadRequest);
                }

                var patientResult =
                    await GetCurrentPatientIdAsync(cancellationToken);

                if (!patientResult.Succeeded)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        patientResult.Message,
                        patientResult.StatusCode,
                        patientResult.Errors);
                }

                var request = await _repository.GetForCancellationAsync(
                    requestId,
                    patientResult.Data!.Value,
                    cancellationToken);

                if (request is null)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        "Prescription request was not found.",
                        StatusCodes.Status404NotFound);
                }

                try
                {
                    request.Cancel();

                    var pharmacies = request.Responses
                        .Where(x => x.PharmacyId != Guid.Empty)
                        .GroupBy(x => x.PharmacyId)
                        .Select(x => x.First())
                        .ToList();

                    foreach (var response in request.Responses)
                    {
                        response.Cancel();
                    }

                    var now = DateTimeOffset.UtcNow;

                    foreach (var response in pharmacies)
                    {
                        var notification =
                            Notification.CreateWhatsApp(
                                response.PharmacyId,
                                $"Prescription request {request.Id} was cancelled by the patient.",
                                now);

                        await _notificationRepository.AddAsync(
                            notification,
                            cancellationToken);
                    }

                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    var result = new PrescriptionRequestCreatedDto
                    {
                        Id = request.Id,
                        Status = request.Status,
                        CreatedAt = request.CreatedAt,
                        ExpiredAt = request.ExpiredAt,
                        ExpiresAt = request.GetExpirationTime()
                    };

                    return ServiceResult<PrescriptionRequestCreatedDto>.Success(
                        result,
                        "Prescription request cancelled successfully.",
                        StatusCodes.Status200OK);
                }
                catch (ConcurrencyConflictException)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        "The prescription request was changed by another operation.",
                        StatusCodes.Status409Conflict);
                }
                catch (InvalidOperationException exception)
                {
                    return ServiceResult<PrescriptionRequestCreatedDto>.Failure(
                        exception.Message,
                        StatusCodes.Status409Conflict);
                }
            }

            public async Task<ServiceResult<PrescriptionRequestPageDto>> GetHistoryAsync(
                PrescriptionRequestListQuery query,
                CancellationToken cancellationToken = default)
            {
                ArgumentNullException.ThrowIfNull(query);

                var patientResult =
                    await GetCurrentPatientIdAsync(cancellationToken);

                if (!patientResult.Succeeded)
                {
                    return ServiceResult<PrescriptionRequestPageDto>.Failure(
                        patientResult.Message,
                        patientResult.StatusCode,
                        patientResult.Errors);
                }

                if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
                {
                    return ServiceResult<PrescriptionRequestPageDto>.Failure(
                        "PageNumber must be at least 1 and PageSize must be between 1 and 100.",
                        StatusCodes.Status400BadRequest);
                }

                var history = await _repository.GetHistoryAsync(
                    patientResult.Data!.Value,
                    query.PageNumber,
                    query.PageSize,
                    cancellationToken);

                return ServiceResult<PrescriptionRequestPageDto>.Success(
                    history,
                    "Prescription request history retrieved successfully.",
                    StatusCodes.Status200OK);
            }

            //-----------------------------------------------------------------------
            //private methods
            //------------------------------------------------------------------------


            private static PrescriptionRequestDetailsDto
        MapDetails(
            IReadOnlyList<PrescriptionRequestDetailsRowDto> rows)
            {
                var firstRow = rows[0];

                var offers =
                    MapOffers(rows);

                var availabilitySummary =
                    MapAvailabilitySummary(offers);

                return new PrescriptionRequestDetailsDto
                {
                    Id = firstRow.RequestId,
                    Status = firstRow.RequestStatus,
                    CreatedAt = firstRow.RequestCreatedAt,
                    ExpiredAt = firstRow.RequestExpiredAt,

                    ExpiresAt =
                        firstRow.RequestCreatedAt.AddMinutes(
                            PrescriptionRequest.ExpirationMinutes),

                    PrescriptionImagePath =
                        firstRow.PrescriptionImagePath,

                    WrittenNote =
                        firstRow.WrittenNote,

                    OffersCount =
                        offers.Count,

                    OffersByAvailability =
                        availabilitySummary,

                    Offers =
                        offers
                };
            }

            private static OfferDto MapOffer(PrescriptionResponse response) =>
                new()
                {
                    Id = response.Id,
                    PharmacyId = response.PharmacyId,
                    PharmacyName = response.Pharmacy.Name,
                    Availability = response.AvailabilityStatus,
                    Items = response.Items.Select(item => new OfferItemDto
                    {
                        Name = item.MedicineName,
                        Quantity = item.Quantity,
                        Price = item.UnitPrice,
                        IsAvailable = item.IsAvailable
                    }).ToList(),
                    TotalPrice = response.AvailabilityStatus == OfferAvailability.NotAvailable ? null : response.Price,
                    Status = response.Status,
                    CreatedAt = response.CreatedAt
                };

            private static IReadOnlyList<PrescriptionOfferSummaryDto>
        MapOffers(
            IReadOnlyList<PrescriptionRequestDetailsRowDto> rows)
            {
                var offers = rows
                    .Where(x => x.OfferId.HasValue)
                    .GroupBy(x => new
                    {
                        OfferId = x.OfferId!.Value,
                        PharmacyId = x.PharmacyId!.Value,
                        x.PharmacyName,
                        Availability = x.Availability!.Value,
                        IsSelected = x.IsSelected!.Value,
                        x.OfferCreatedAt,
                        x.OfferDetails
                    })
                    .Select(group => new PrescriptionOfferSummaryDto
                    {
                        Id = group.Key.OfferId,

                        PharmacyId =
                            group.Key.PharmacyId,

                        PharmacyName =
                            group.Key.PharmacyName ?? string.Empty,

                        Availability =
                            group.Key.Availability,

                        IsSelected =
                            group.Key.IsSelected,

                        CreatedAt =
                            group.Key.OfferCreatedAt!.Value,

                        Details =
                            group.Key.OfferDetails,

                        Price =
                            group.Sum(x => x.ItemTotal)
                    })
                    .ToList();

                return offers;
            }
            private static IReadOnlyList<
        PrescriptionOfferAvailabilitySummaryDto>
        MapAvailabilitySummary(
            IReadOnlyList<PrescriptionOfferSummaryDto> offers)
            {
                return offers
                    .GroupBy(x => x.Availability)
                    .OrderBy(x => x.Key)
                    .Select(group =>
                        new PrescriptionOfferAvailabilitySummaryDto
                        {
                            Availability = group.Key,
                            Count = group.Count()
                        })
                    .ToList();
            }
            private async Task<ServiceResult<Guid?>>
        GetCurrentPatientIdAsync(
            CancellationToken cancellationToken)
            {
                if (!_currentUser.IsAuthenticated ||
                    !_currentUser.UserId.HasValue)
                {
                    return ServiceResult<Guid?>.Failure(
                        "Authentication is required.",
                        StatusCodes.Status401Unauthorized);
                }

                var patientId = _currentUser.UserId.Value;

                var patient =
                    await _patientRepository.FirstOrDefaultAsync(
                        x => x.Id == patientId);

                return patient is null
                    ? ServiceResult<Guid?>.Failure(
                        "Patient was not found.",
                        StatusCodes.Status404NotFound)
                    : ServiceResult<Guid?>.Success(
                        patientId,
                        "Patient found.",
                        StatusCodes.Status200OK);
            }
        }
    }
