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

        public async Task<ServiceResult<OfferDto>> CreateOfferAsync(Guid requestId, CreateOfferDto offer, CancellationToken cancellationToken = default)
        {
            if (requestId == Guid.Empty)
                return ServiceResult<OfferDto>.Failure("Request id is required.", StatusCodes.Status400BadRequest);

            var validationMessage = ValidateOffer(offer);
            if (validationMessage is not null)
                return ServiceResult<OfferDto>.Failure(validationMessage, StatusCodes.Status400BadRequest);

            var pharmacyResult = await GetCurrentPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<OfferDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            var pharmacy = pharmacyResult.Data!;
            if (!pharmacy.CanOperate())
                return ServiceResult<OfferDto>.Failure("Your pharmacy must be active and approved to submit offers.", StatusCodes.Status403Forbidden);

            var recipient = await _requestRepository.GetRecipientRequestForOfferAsync(requestId, pharmacy.Id, cancellationToken);
            if (recipient is null)
                return ServiceResult<OfferDto>.Failure("This request was not broadcast to your pharmacy.", StatusCodes.Status403Forbidden);

            var request = recipient.PrescriptionRequest;
            if (request.Status != PrescriptionRequestStatus.Open || request.IsExpired())
                return ServiceResult<OfferDto>.Failure("Offers can only be submitted to open, unexpired requests.", StatusCodes.Status409Conflict);

            if (request.Responses.Any(response => response.PharmacyId == pharmacy.Id))
                return ServiceResult<OfferDto>.Failure("Your pharmacy has already submitted an offer for this request. Update the existing offer instead.", StatusCodes.Status409Conflict);

            var response = PrescriptionResponse.Create(request.Id, pharmacy.Id, offer.Availability, offer.Note);
            foreach (var item in offer.Items)
                response.AddItem(item.Name, item.Quantity, item.Price, item.IsAvailable);

            try
            {
                request.AddResponse(response);
                await _requestRepository.AddResponseAsync(response, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicatePrescriptionOfferException)
            {
                return ServiceResult<OfferDto>.Failure("Your pharmacy has already submitted an offer for this request. Update the existing offer instead.", StatusCodes.Status409Conflict);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<OfferDto>.Failure("The offer could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
            }
            catch (InvalidOperationException exception)
            {
                return ServiceResult<OfferDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
            }

            return ServiceResult<OfferDto>.Success(MapOffer(response, pharmacy), "Offer submitted successfully.", StatusCodes.Status201Created);
        }

        public async Task<ServiceResult<OfferDto>> UpdateOfferAsync(Guid offerId, CreateOfferDto offer, CancellationToken cancellationToken = default)
        {
            if (offerId == Guid.Empty)
                return ServiceResult<OfferDto>.Failure("Offer id is required.", StatusCodes.Status400BadRequest);

            var validationMessage = ValidateOffer(offer);
            if (validationMessage is not null)
                return ServiceResult<OfferDto>.Failure(validationMessage, StatusCodes.Status400BadRequest);

            var pharmacyResult = await GetCurrentPharmacyAsync(cancellationToken);
            if (!pharmacyResult.Succeeded)
                return ServiceResult<OfferDto>.Failure(pharmacyResult.Message, pharmacyResult.StatusCode, pharmacyResult.Errors);

            var pharmacy = pharmacyResult.Data!;
            if (!pharmacy.CanOperate())
                return ServiceResult<OfferDto>.Failure("Your pharmacy must be active and approved to update offers.", StatusCodes.Status403Forbidden);

            var response = await _requestRepository.GetOfferForPharmacyAsync(offerId, pharmacy.Id, cancellationToken);
            if (response is null)
                return ServiceResult<OfferDto>.Failure("Offer was not found.", StatusCodes.Status404NotFound);

            if (!response.PrescriptionRequest.Recipients.Any(recipient => recipient.PharmacyId == pharmacy.Id))
                return ServiceResult<OfferDto>.Failure("This request was not broadcast to your pharmacy.", StatusCodes.Status403Forbidden);

            var request = response.PrescriptionRequest;
            if (request.Status != PrescriptionRequestStatus.Open || request.IsExpired())
                return ServiceResult<OfferDto>.Failure("Offers can only be edited while the request is open and unexpired.", StatusCodes.Status409Conflict);

            if (response.Status != OfferStatus.Pending)
                return ServiceResult<OfferDto>.Failure("Only pending offers can be edited.", StatusCodes.Status409Conflict);

            try
            {
                request.UpdateResponse(response, offer.Availability, offer.Note, ToDomainItems(offer.Items));
                _requestRepository.AddResponseItems(response.Items);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                return ServiceResult<OfferDto>.Failure("The offer could not be saved because its data changed. Refresh and try again.", StatusCodes.Status409Conflict);
            }
            catch (InvalidOperationException exception)
            {
                return ServiceResult<OfferDto>.Failure(exception.Message, StatusCodes.Status409Conflict);
            }

            return ServiceResult<OfferDto>.Success(MapOffer(response, pharmacy), "Offer updated successfully.");
        }

        private static string? ValidateOffer(CreateOfferDto offer)
        {
            if (!Enum.IsDefined(offer.Availability))
                return "Offer availability is invalid.";

            if (offer.Items is null)
                return "Offer items are required.";

            if (offer.Note?.Length > 4000)
                return "Offer note cannot exceed 4000 characters.";

            var items = offer.Items;
            if (offer.Availability == OfferAvailability.NotAvailable)
                return items.Count == 0 && offer.TotalPrice is null ? null : "NotAvailable offers cannot include items or a total price.";

            if (items.Count == 0)
                return "Full and Partial offers must include items.";

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hasAvailableItem = false;
            var hasUnavailableItem = false;
            decimal totalPrice = 0;

            foreach (var item in items)
            {
                if (item is null || string.IsNullOrWhiteSpace(item.Name) || item.Name.Trim().Length > 300)
                    return "Every offer item must have a name of at most 300 characters.";

                if (item.Quantity <= 0)
                    return "Offer item quantities must be greater than zero.";

                if (!names.Add(item.Name.Trim()))
                    return "Offer item names must be unique.";

                if (offer.Availability == OfferAvailability.Full && !item.IsAvailable)
                    return "Full offers can only contain available items.";

                if (item.IsAvailable)
                {
                    hasAvailableItem = true;
                    if (!item.Price.HasValue || item.Price < 0 || item.Price > 9999999999999999.99m || decimal.Round(item.Price.Value, 2) != item.Price.Value)
                        return "Available offer items must have a nonnegative price with at most two decimal places.";

                    try
                    {
                        totalPrice += item.Quantity * item.Price.Value;
                    }
                    catch (OverflowException)
                    {
                        return "The total price exceeds the supported range.";
                    }
                }
                else
                {
                    hasUnavailableItem = true;
                    if (item.Price.HasValue)
                        return "Unavailable offer items cannot have a price.";
                }
            }

            if (offer.Availability == OfferAvailability.Partial && (!hasAvailableItem || !hasUnavailableItem))
                return "Partial offers must include both available and unavailable items.";

            if (offer.TotalPrice.HasValue && offer.TotalPrice.Value != totalPrice)
                return "TotalPrice must equal the sum of available item prices.";

            return null;
        }

        private static IEnumerable<(string MedicineName, int Quantity, decimal? UnitPrice, bool IsAvailable)> ToDomainItems(IEnumerable<OfferItemDto> items) =>
            items.Select(item => (item.Name.Trim(), item.Quantity, item.Price, item.IsAvailable));

        private static OfferDto MapOffer(PrescriptionResponse response, Pharmacy pharmacy) =>
            new()
            {
                Id = response.Id,
                PharmacyId = response.PharmacyId,
                PharmacyName = pharmacy.Name,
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

