using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public sealed class PrescriptionRequest
    {
        public const int ExpirationMinutes = 20;

        private PrescriptionRequest()
        {
        }

        private PrescriptionRequest(
            Patient patient,
            string? prescriptionImagePath,
            string? writtenNote,
            DateTime createdAt)
        {
            if (patient.Id == Guid.Empty)
            {
                throw new ArgumentException(
                    "Patient id is required.",
                    nameof(patient));
            }

            if (string.IsNullOrWhiteSpace(prescriptionImagePath) &&
                string.IsNullOrWhiteSpace(writtenNote))
            {
                throw new ArgumentException(
                    "Prescription image or written note is required.");
            }

            if (createdAt.Kind != DateTimeKind.Utc)
            {
                createdAt = createdAt.ToUniversalTime();
            }

            Id = Guid.NewGuid();
            PatientId = patient.Id;
            PatientName = $"{patient.FirstName} {patient.LastName}".Trim();
            PatientPhoneNumber = patient.PhoneNumber!;
            PatientGovernorate = patient.Governorate;
            PatientDistrict = patient.District;
            PatientStreet = patient.Street;
            PatientLandmark = patient.Landmark;
            PatientLatitude = patient.GpsLocation.Y;
            PatientLongitude = patient.GpsLocation.X;
            PrescriptionImagePath =
                string.IsNullOrWhiteSpace(prescriptionImagePath)
                    ? null
                    : prescriptionImagePath.Trim();
            WrittenNote =
                string.IsNullOrWhiteSpace(writtenNote)
                    ? null
                    : writtenNote.Trim();
            Status = PrescriptionRequestStatus.Open;
            CreatedAt = createdAt;
        }

        public Guid Id { get; private set; }

        public Guid PatientId { get; private set; }

        public Patient Patient { get; private set; } = null!;
        public string PatientName { get; private set; } = string.Empty;

        public string PatientPhoneNumber { get; private set; } = string.Empty;

        public string PatientGovernorate { get; private set; } = string.Empty;

        public string PatientDistrict { get; private set; } = string.Empty;

        public string PatientStreet { get; private set; } = string.Empty;

        public string PatientLandmark { get; private set; } = string.Empty;

        public double PatientLatitude { get; private set; }

        public double PatientLongitude { get; private set; }

        public string? PrescriptionImagePath { get; private set; }

        public string? WrittenNote { get; private set; }

        public PrescriptionRequestStatus Status { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; private set; }

        public DateTime? ExpiredAt { get; private set; }

        public DateTime? CompletedAt { get; private set; }

        public DateTime? CancelledAt { get; private set; }

        public ICollection<PrescriptionResponse> Responses { get; private set; }
            = new List<PrescriptionResponse>();

        public ICollection<PrescriptionRequestRecipient> Recipients { get; private set; }
            = new List<PrescriptionRequestRecipient>();

        public static PrescriptionRequest Create(
            Patient patient,
            string? prescriptionImagePath,
            string? writtenNote,
            DateTime? createdAt = null)
        {
            return new PrescriptionRequest(
                patient,
                prescriptionImagePath,
                writtenNote,
                createdAt ?? DateTime.UtcNow);
        }

        public void AddRecipient(Guid pharmacyId, DateTimeOffset deliveredAt)
        {
            if (Recipients.Any(recipient => recipient.PharmacyId == pharmacyId))
                throw new InvalidOperationException("The pharmacy already received this request.");

            Recipients.Add(PrescriptionRequestRecipient.Create(Id, pharmacyId, deliveredAt));
        }

        public void AddResponse(PrescriptionResponse response)
        {
            ArgumentNullException.ThrowIfNull(response);
            EnsureCanReceiveResponses();

            if (Status != PrescriptionRequestStatus.Open)
                throw new InvalidOperationException("Offers can only be submitted to open requests.");

            if (response.PrescriptionRequestId != Id)
                throw new InvalidOperationException("The offer belongs to another request.");

            if (Responses.Any(item => item.PharmacyId == response.PharmacyId))
                throw new InvalidOperationException("This pharmacy has already submitted an offer.");

            Responses.Add(response);
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateResponse(
            PrescriptionResponse response,
            OfferAvailability availabilityStatus,
            string? details,
            IEnumerable<(string MedicineName, int Quantity, decimal? UnitPrice, bool IsAvailable)> items)
        {
            EnsureCanReceiveResponses();

            if (Status != PrescriptionRequestStatus.Open)
                throw new InvalidOperationException("Offers can only be edited while the request is open.");

            if (!Responses.Any(item => item.Id == response.Id))
                throw new InvalidOperationException("The offer does not belong to this request.");

            response.ReplaceOffer(availabilityStatus, details, items);
            UpdatedAt = DateTime.UtcNow;
        }

        public void UpdateContent(string? prescriptionImagePath, string? writtenNote, DateTime? updatedAt = null)
        {
            var now = updatedAt ?? DateTime.UtcNow;
            if (Status != PrescriptionRequestStatus.Open || IsExpired(now))
                throw new InvalidOperationException("Only open, unexpired requests can be edited.");

            if (Responses.Count != 0)
                throw new InvalidOperationException("A request cannot be edited after a pharmacy has responded.");

            if (string.IsNullOrWhiteSpace(prescriptionImagePath) && string.IsNullOrWhiteSpace(writtenNote))
                throw new ArgumentException("Prescription image or written note is required.");

            PrescriptionImagePath = string.IsNullOrWhiteSpace(prescriptionImagePath) ? null : prescriptionImagePath.Trim();
            WrittenNote = string.IsNullOrWhiteSpace(writtenNote) ? null : writtenNote.Trim();
            UpdatedAt = now;
        }

        public DateTime GetExpirationTime()
        {
            return CreatedAt.AddMinutes(ExpirationMinutes);
        }

        public bool IsExpired(DateTime? now = null)
        {
            if (Status == PrescriptionRequestStatus.PartiallyAccepted ||
                Status == PrescriptionRequestStatus.Completed ||
                Status == PrescriptionRequestStatus.Cancelled ||
                Status == PrescriptionRequestStatus.Expired)
            {
                return false;
            }

            var currentTime = now ?? DateTime.UtcNow;
            return currentTime >= GetExpirationTime();
        }

        public void ExpireIfNeeded(DateTime? now = null)
        {
            if (Status == PrescriptionRequestStatus.PartiallyAccepted ||
                Status == PrescriptionRequestStatus.Completed ||
                Status == PrescriptionRequestStatus.Cancelled ||
                Status == PrescriptionRequestStatus.Expired)
            {
                return;
            }

            var currentTime = now ?? DateTime.UtcNow;

            if (currentTime < GetExpirationTime())
            {
                return;
            }

            Status = PrescriptionRequestStatus.Expired;
            ExpiredAt = currentTime;
            UpdatedAt = currentTime;
        }

        public void MarkInReview()
        {
            EnsureCanBeModified();

            if (Status != PrescriptionRequestStatus.Open)
            {
                throw new InvalidOperationException(
                    "Only open prescription requests can be moved to review.");
            }

            Status = PrescriptionRequestStatus.InReview;
            UpdatedAt = DateTime.UtcNow;
        }

        public void SelectResponse(Guid responseId)
        {
            EnsureCanReceiveResponses();

            if (responseId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Response id is required.",
                    nameof(responseId));
            }

            var response = Responses.SingleOrDefault(x => x.Id == responseId);

            if (response is null)
            {
                throw new InvalidOperationException(
                    "Prescription response was not found.");
            }

            response.Select();
            Status = PrescriptionRequestStatus.PartiallyAccepted;
            CompletedAt = null;
            UpdatedAt = DateTime.UtcNow;
        }

        public void UnselectResponse(Guid responseId)
        {
            if (Status == PrescriptionRequestStatus.Completed ||
                Status == PrescriptionRequestStatus.Cancelled ||
                Status == PrescriptionRequestStatus.Expired)
            {
                throw new InvalidOperationException(
                    "This prescription request cannot be modified.");
            }

            var response = Responses.SingleOrDefault(x => x.Id == responseId);

            if (response is null)
            {
                throw new InvalidOperationException(
                    "Prescription response was not found.");
            }

            response.Unselect();

            Status = Responses.Any(x => x.IsSelected)
                ? PrescriptionRequestStatus.PartiallyAccepted
                : PrescriptionRequestStatus.InReview;

            UpdatedAt = DateTime.UtcNow;
        }

        public void CompleteSelection()
        {
            EnsureCanReceiveResponses();

            if (!Responses.Any(x => x.IsSelected))
            {
                throw new InvalidOperationException(
                    "At least one response must be selected before completion.");
            }

            Status = PrescriptionRequestStatus.Completed;
            CompletedAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Cancel()
        {
            ExpireIfNeeded();

            if (Status != PrescriptionRequestStatus.Open)
            {
                throw new InvalidOperationException(
                    "Only open prescription requests can be cancelled.");
            }

            Status = PrescriptionRequestStatus.Cancelled;
            CancelledAt = DateTime.UtcNow;
            UpdatedAt = DateTime.UtcNow;
        }

        private void EnsureCanReceiveResponses()
        {
            ExpireIfNeeded();

            if (Status == PrescriptionRequestStatus.Expired)
            {
                throw new InvalidOperationException(
                    "Prescription request has expired.");
            }

            if (Status == PrescriptionRequestStatus.Cancelled)
            {
                throw new InvalidOperationException(
                    "Cancelled prescription requests cannot receive responses.");
            }

            if (Status == PrescriptionRequestStatus.Completed)
            {
                throw new InvalidOperationException(
                    "Completed prescription requests cannot receive responses.");
            }
        }

        private void EnsureCanBeModified()
        {
            ExpireIfNeeded();

            if (Status == PrescriptionRequestStatus.Expired)
            {
                throw new InvalidOperationException(
                    "Prescription request has expired.");
            }

            if (Status == PrescriptionRequestStatus.Cancelled)
            {
                throw new InvalidOperationException(
                    "Cancelled prescription requests cannot be modified.");
            }

            if (Status == PrescriptionRequestStatus.Completed)
            {
                throw new InvalidOperationException(
                    "Completed prescription requests cannot be modified.");
            }
        }
    }
}
