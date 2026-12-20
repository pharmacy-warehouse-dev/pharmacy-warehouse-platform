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
            Guid patientId,
            string? prescriptionImagePath,
            string? writtenNote,
            DateTime createdAt)
        {
            if (patientId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Patient id is required.",
                    nameof(patientId));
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
            PatientId = patientId;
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

        public static PrescriptionRequest Create(
            Guid patientId,
            string? prescriptionImagePath,
            string? writtenNote,
            DateTime? createdAt = null)
        {
            return new PrescriptionRequest(
                patientId,
                prescriptionImagePath,
                writtenNote,
                createdAt ?? DateTime.UtcNow);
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