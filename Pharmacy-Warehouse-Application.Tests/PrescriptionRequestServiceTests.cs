using Microsoft.AspNetCore.Http.Internal;
using Microsoft.Extensions.Logging;
using Moq;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Patient.prescription;
using Pharmacy_Warehouse_Application.Interfaces.currentuser;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Services;
using pharmacy_warehouse_Domain.Enums.agentenum;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Tests
{
    public sealed class PrescriptionRequestServiceTests
    {
        private readonly Mock<ICurrentUserService> _currentUser = new();
        private readonly Mock<IImageStorageService> _imageStorage = new();
        private readonly Mock<IPrescriptionRequestRepository> _repository = new();
        private readonly Mock<ICancellableRepository<Notification>> _notificationRepository = new();
        private readonly Mock<ICancellableRepository<Patient>> _patientRepository = new();
        private readonly Mock<ICancellableUnitOfWork> _unitOfWork = new();
        private readonly Mock<ILogger<PrescriptionRequestService>> _logger = new();
        private readonly PrescriptionRequestService _sut;
        private readonly Patient _patient = new Patient("patient@test.com", "01000000000", "Test", "Patient", "Cairo", "Nasr City", "Street", "Landmark", "01000000000", 30, 31);
        private readonly Guid _patientId = Guid.NewGuid();

        public PrescriptionRequestServiceTests()
        {
            _patient.Id = _patientId;

            _sut = new PrescriptionRequestService(
                _currentUser.Object,
                _imageStorage.Object,
                _repository.Object,
                _notificationRepository.Object,
                _patientRepository.Object,
                _unitOfWork.Object,
                _logger.Object);

            _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            _unitOfWork
                .Setup(x => x.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
                .Returns<Func<CancellationToken, Task>, CancellationToken>((operation, token) => operation(token));
            _repository
                .Setup(x => x.GetOperationalPharmaciesInGovernorateAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Pharmacy>());
            _patientRepository
                .Setup(x => x.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Patient, bool>>>()))
                .ReturnsAsync(_patient);
        }

        [Fact]
        public async Task CreateAsync_WhenUnauthenticated_Returns401WithoutTouchingDependencies()
        {
            _currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);
            _currentUser.SetupGet(x => x.UserId).Returns((Guid?)null);

            var result = await _sut.CreateAsync(new CreatePrescriptionRequestDto { WrittenNote = "note" });

            AssertFailure(result, 401, "Authentication is required.");
            _patientRepository.VerifyNoOtherCalls();
            _repository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task CreateAsync_WhenPatientDoesNotExist_Returns404()
        {
            SetupAuthenticated();
            _patientRepository
                .Setup(x => x.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<Patient, bool>>>()))
                .ReturnsAsync((Patient?)null);

            var result = await _sut.CreateAsync(new CreatePrescriptionRequestDto { WrittenNote = "note" });

            AssertFailure(result, 404, "Patient was not found.");
            _repository.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task CreateAsync_WhenImageAndNoteAreMissing_Returns400(string? note)
        {
            SetupAuthenticated();

            var result = await _sut.CreateAsync(new CreatePrescriptionRequestDto { WrittenNote = note });

            AssertFailure(result, 400, "Prescription image or written note is required.");
            _repository.VerifyNoOtherCalls();
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_WhenNoteExceedsLimit_Returns400WithoutUploading()
        {
            SetupAuthenticated();

            var result = await _sut.CreateAsync(new CreatePrescriptionRequestDto { WrittenNote = new string('x', 4001) });

            AssertFailure(result, 400, "Written note cannot exceed 4000 characters.");
            _imageStorage.VerifyNoOtherCalls();
            _repository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task CreateAsync_WithNote_TrimsNotePersistsAndReturnsCorrectDto()
        {
            SetupAuthenticated();
            PrescriptionRequest? added = null;
            _repository.Setup(x => x.AddAsync(It.IsAny<PrescriptionRequest>(), It.IsAny<CancellationToken>()))
                .Callback<PrescriptionRequest, CancellationToken>((entity, _) => added = entity)
                .Returns(Task.CompletedTask);

            var result = await _sut.CreateAsync(new CreatePrescriptionRequestDto { WrittenNote = "  dosage note  " });

            Assert.True(result.Succeeded);
            Assert.Equal(201, result.StatusCode);
            Assert.Equal("Prescription request created successfully.", result.Message);
            Assert.NotNull(added);
            Assert.NotNull(result.Data);
            Assert.Equal(added!.Id, result.Data!.Id);
            Assert.Equal(PrescriptionRequestStatus.Open, result.Data.Status);
            Assert.Equal("dosage note", added.WrittenNote);
            Assert.Null(added.PrescriptionImagePath);
            Assert.Equal(added.CreatedAt.AddMinutes(PrescriptionRequest.ExpirationMinutes), result.Data.ExpiresAt);
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WithImage_UploadsPersistsAndReturnsStorageIndependentData()
        {
            SetupAuthenticated();
            var file = new FormFile(new MemoryStream(new byte[] { 1, 2 }), 0, 2, "file", "rx.jpg");
            _imageStorage.Setup(x => x.UploadPrescriptionAsync(file, It.IsAny<CancellationToken>())).ReturnsAsync("prescriptions/rx.jpg");
            PrescriptionRequest? added = null;
            _repository.Setup(x => x.AddAsync(It.IsAny<PrescriptionRequest>(), It.IsAny<CancellationToken>()))
                .Callback<PrescriptionRequest, CancellationToken>((entity, _) => added = entity)
                .Returns(Task.CompletedTask);

            var result = await _sut.CreateAsync(new CreatePrescriptionRequestDto { PrescriptionImage = file });

            Assert.True(result.Succeeded);
            Assert.Equal(201, result.StatusCode);
            Assert.NotNull(added);
            Assert.Equal("prescriptions/rx.jpg", added!.PrescriptionImagePath);
            Assert.Equal(added.Id, result.Data!.Id);
            _imageStorage.Verify(x => x.UploadPrescriptionAsync(file, It.IsAny<CancellationToken>()), Times.Once);
            _repository.Verify(x => x.AddAsync(added, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenUploadReturnsInvalidData_Returns400AndDeletesUploadedFile()
        {
            SetupAuthenticated();
            var file = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "file", "rx.jpg");
            _imageStorage.Setup(x => x.UploadPrescriptionAsync(file, It.IsAny<CancellationToken>())).ReturnsAsync("uploaded-key");
            _repository.Setup(x => x.AddAsync(It.IsAny<PrescriptionRequest>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidDataException("invalid request"));

            var result = await _sut.CreateAsync(new CreatePrescriptionRequestDto { PrescriptionImage = file });

            AssertFailure(result, 400, "invalid request");
            _imageStorage.Verify(x => x.DeleteAsync("uploaded-key", CancellationToken.None), Times.Once);
        }

        [Fact]
        public async Task GetMineAsync_WithStatus_ReturnsRepositoryPageAndParsedStatus()
        {
            SetupAuthenticated();
            var query = new PrescriptionRequestListQuery { Status = "cancelled", PageNumber = 2, PageSize = 5 };
            var page = new PrescriptionRequestPageDto { PageNumber = 2, PageSize = 5, TotalCount = 1, Items = Array.Empty<PrescriptionRequestListItemDto>() };
            _repository.Setup(x => x.GetByPatientIdAsync(_patientId, PrescriptionRequestStatus.Cancelled, 2, 5, It.IsAny<CancellationToken>())).ReturnsAsync(page);

            var result = await _sut.GetMineAsync(query);

            Assert.True(result.Succeeded);
            Assert.Same(page, result.Data);
            Assert.Equal(200, result.StatusCode);
            _repository.Verify(x => x.GetByPatientIdAsync(_patientId, PrescriptionRequestStatus.Cancelled, 2, 5, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetMineAsync_WithInvalidStatus_Returns400WithoutRepositoryCall()
        {
            SetupAuthenticated();

            var result = await _sut.GetMineAsync(new PrescriptionRequestListQuery { Status = "not-a-status" });

            AssertFailure(result, 400, "Invalid prescription request status.");
            _repository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task GetDetailsAsync_WhenRowsExist_MapsOffersPricesAndAvailabilitySummary()
        {
            SetupAuthenticated();
            var requestId = Guid.NewGuid();
            var pharmacyId = Guid.NewGuid();
            var offerId = Guid.NewGuid();
            var createdAt = new DateTime(2026, 12, 21, 10, 0, 0, DateTimeKind.Utc);
            var rows = new[]
            {
            new PrescriptionRequestDetailsRowDto { RequestId = requestId, RequestStatus = PrescriptionRequestStatus.InReview, RequestCreatedAt = createdAt, WrittenNote = "note", OfferId = offerId, PharmacyId = pharmacyId, PharmacyName = "Pharmacy", Availability = OfferAvailability.Full, IsSelected = true, OfferCreatedAt = createdAt.AddMinutes(1), OfferDetails = "fast", ItemTotal = 12.50m },
            new PrescriptionRequestDetailsRowDto { RequestId = requestId, RequestStatus = PrescriptionRequestStatus.InReview, RequestCreatedAt = createdAt, WrittenNote = "note", OfferId = offerId, PharmacyId = pharmacyId, PharmacyName = "Pharmacy", Availability = OfferAvailability.Full, IsSelected = true, OfferCreatedAt = createdAt.AddMinutes(1), OfferDetails = "fast", ItemTotal = 7.50m },
            new PrescriptionRequestDetailsRowDto { RequestId = requestId, RequestStatus = PrescriptionRequestStatus.InReview, RequestCreatedAt = createdAt, OfferId = null }
        };
            _repository.Setup(x => x.GetDetailsRowsAsync(requestId, _patientId, It.IsAny<CancellationToken>())).ReturnsAsync(rows);

            var result = await _sut.GetDetailsAsync(requestId);

            Assert.True(result.Succeeded);
            Assert.Equal(requestId, result.Data!.Id);
            Assert.Equal("note", result.Data.WrittenNote);
            Assert.Equal(createdAt.AddMinutes(PrescriptionRequest.ExpirationMinutes), result.Data.ExpiresAt);
            Assert.Equal(1, result.Data.OffersCount);
            var offer = Assert.Single(result.Data.Offers);
            Assert.Equal(20m, offer.Price);
            Assert.Equal("Pharmacy", offer.PharmacyName);
            var summary = Assert.Single(result.Data.OffersByAvailability);
            Assert.Equal(OfferAvailability.Full, summary.Availability);
            Assert.Equal(1, summary.Count);
        }

        [Fact]
        public async Task GetDetailsAsync_WhenRequestDoesNotExist_Returns404()
        {
            SetupAuthenticated();
            _repository.Setup(x => x.GetDetailsRowsAsync(It.IsAny<Guid>(), _patientId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PrescriptionRequestDetailsRowDto>());

            var result = await _sut.GetDetailsAsync(Guid.NewGuid());

            AssertFailure(result, 404, "Prescription request was not found.");
        }

        [Fact]
        public async Task CancelAsync_CancelsRequestResponsesNotifiesEachDistinctPharmacyAndReturnsDto()
        {
            SetupAuthenticated();
            var request = PrescriptionRequest.Create(_patient, null, "note", DateTime.UtcNow.AddMinutes(-1));
            var pharmacyId = Guid.NewGuid();
            request.Responses.Add(PrescriptionResponse.Create(request.Id, pharmacyId, OfferAvailability.Full, "offer"));
            request.Responses.Add(PrescriptionResponse.Create(request.Id, pharmacyId, OfferAvailability.Partial, "another"));
            var secondPharmacyId = Guid.NewGuid();
            request.Responses.Add(PrescriptionResponse.Create(request.Id, secondPharmacyId, OfferAvailability.Full));
            _repository.Setup(x => x.GetForCancellationAsync(request.Id, _patientId, It.IsAny<CancellationToken>())).ReturnsAsync(request);
            var notifications = new List<Notification>();
            _notificationRepository.Setup(x => x.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
                .Callback<Notification, CancellationToken>((entity, _) => notifications.Add(entity)).Returns(Task.CompletedTask);

            var result = await _sut.CancelAsync(request.Id);

            Assert.True(result.Succeeded);
            Assert.Equal(200, result.StatusCode);
            Assert.Equal(PrescriptionRequestStatus.Cancelled, result.Data!.Status);
            Assert.All(request.Responses, response => Assert.Equal(OfferStatus.Cancelled, response.Status));
            Assert.Equal(2, notifications.Count);
            Assert.Contains(notifications, x => x.UserId == pharmacyId && x.Type == NotificationType.InApp);
            Assert.Contains(notifications, x => x.UserId == secondPharmacyId && x.Type == NotificationType.InApp);
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CancelAsync_WhenRequestIsAlreadyCompleted_Returns409AndDoesNotSave()
        {
            SetupAuthenticated();
            var request = PrescriptionRequest.Create(_patient, null, "note");
            request.MarkInReview();
            _repository.Setup(x => x.GetForCancellationAsync(request.Id, _patientId, It.IsAny<CancellationToken>())).ReturnsAsync(request);

            var result = await _sut.CancelAsync(request.Id);

            AssertFailure(result, 409, "Only open prescription requests can be cancelled.");
            _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CancelAsync_WhenSaveHasConcurrencyConflict_Returns409()
        {
            SetupAuthenticated();
            var request = PrescriptionRequest.Create(_patient, null, "note");
            _repository.Setup(x => x.GetForCancellationAsync(request.Id, _patientId, It.IsAny<CancellationToken>())).ReturnsAsync(request);
            _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new ConcurrencyConflictException(new Exception("conflict")));

            var result = await _sut.CancelAsync(request.Id);

            AssertFailure(result, 409, "The prescription request was changed by another operation.");
        }

        [Theory]
        [InlineData(0, 20)]
        [InlineData(1, 101)]
        public async Task GetHistoryAsync_WhenPagingIsInvalid_Returns400(int pageNumber, int pageSize)
        {
            SetupAuthenticated();

            var result = await _sut.GetHistoryAsync(new PrescriptionRequestListQuery { PageNumber = pageNumber, PageSize = pageSize });

            AssertFailure(result, 400, "PageNumber must be at least 1 and PageSize must be between 1 and 100.");
            _repository.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task GetHistoryAsync_WhenValid_ReturnsHistoryPage()
        {
            SetupAuthenticated();
            var page = new PrescriptionRequestPageDto { PageNumber = 1, PageSize = 20, TotalCount = 3 };
            _repository.Setup(x => x.GetHistoryAsync(_patientId, 1, 20, It.IsAny<CancellationToken>())).ReturnsAsync(page);

            var result = await _sut.GetHistoryAsync(new PrescriptionRequestListQuery());

            Assert.True(result.Succeeded);
            Assert.Same(page, result.Data);
            Assert.Equal("Prescription request history retrieved successfully.", result.Message);
        }

        private void SetupAuthenticated()
        {
            _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
            _currentUser.SetupGet(x => x.UserId).Returns(_patientId);
        }

        private static void AssertFailure<T>(ServiceResult<T> result, int statusCode, string message)
        {
            Assert.False(result.Succeeded);
            Assert.Equal(statusCode, result.StatusCode);
            Assert.Equal(message, result.Message);
            Assert.Null(result.Data);
        }
    }
}
