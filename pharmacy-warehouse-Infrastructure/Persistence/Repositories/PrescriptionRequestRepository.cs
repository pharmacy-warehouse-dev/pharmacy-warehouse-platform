using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.DTO.Patient.prescription;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{
    public sealed class PrescriptionRequestRepository
        : IPrescriptionRequestRepository
    {
        private readonly ApplicationDbContext _context;

        public PrescriptionRequestRepository(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(
            PrescriptionRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            await _context.PrescriptionRequests.AddAsync(
                request,
                cancellationToken);
        }

        public async Task AddResponseAsync(
            PrescriptionResponse response,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(response);

            await _context.PrescriptionResponses.AddAsync(
                response,
                cancellationToken);
        }

        public void AddResponseItems(IEnumerable<PrescriptionResponseItem> items)
        {
            ArgumentNullException.ThrowIfNull(items);

            _context.PrescriptionResponseItems.AddRange(items);
        }


        public async Task<PrescriptionRequestPageDto>
         GetByPatientIdAsync(
             Guid patientId,
             PrescriptionRequestStatus? status,
             int pageNumber,
             int pageSize,
             CancellationToken cancellationToken = default)
        {
            var query = _context.PrescriptionRequests
                .AsNoTracking()
                .Where(x => x.PatientId == patientId);

            if (status.HasValue)
            {
                query = query.Where(x => x.Status == status.Value);
            }

            var totalCount =
                await query.CountAsync(cancellationToken);

            var requests = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Include(request => request.Responses.Where(response => response.Status == OfferStatus.Approved))
                    .ThenInclude(response => response.Pharmacy)
                .Include(request => request.Responses.Where(response => response.Status == OfferStatus.Approved))
                    .ThenInclude(response => response.Items)
                .AsSplitQuery()
                .ToListAsync(cancellationToken);

            var requestIds = requests.Select(request => request.Id).ToArray();
            var offerCounts = await _context.PrescriptionResponses
                .AsNoTracking()
                .Where(response => requestIds.Contains(response.PrescriptionRequestId))
                .GroupBy(response => response.PrescriptionRequestId)
                .Select(group => new { RequestId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(item => item.RequestId, item => item.Count, cancellationToken);

            var items = requests.Select(request =>
            {
                var approvedOffers = request.Responses
                    .OrderByDescending(response => response.CreatedAt)
                    .Select(response => new ApprovedOfferSummaryDto
                    {
                        OfferId = response.Id,
                        PharmacyName = response.Pharmacy.Name,
                        Availability = response.AvailabilityStatus,
                        TotalPrice = response.Price
                    })
                    .ToList();

                return new PrescriptionRequestListItemDto
                {
                    Id = request.Id,
                    Status = request.Status,
                    CreatedAt = request.CreatedAt,
                    ExpiresAt = request.GetExpirationTime(),
                    OffersCount = offerCounts.GetValueOrDefault(request.Id),
                    ApprovedOffers = approvedOffers,
                    TotalPrice = approvedOffers.Sum(offer => offer.TotalPrice ?? 0m)
                };
            }).ToList();

            return new PrescriptionRequestPageDto
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }


        public async Task<IReadOnlyList<PrescriptionRequestDetailsRowDto>>
            GetDetailsRowsAsync(
                Guid requestId,
                Guid patientId,
                CancellationToken cancellationToken = default)
        {
            var rows = await
            (
                from request in _context.PrescriptionRequests
                    .AsNoTracking()

                join response in _context.PrescriptionResponses
                    on request.Id equals response.PrescriptionRequestId
                    into responses

                from response in responses.DefaultIfEmpty()

                join pharmacy in _context.Pharmacies
                    on response.PharmacyId equals pharmacy.Id
                    into pharmacies

                from pharmacy in pharmacies.DefaultIfEmpty()

                join item in _context.PrescriptionResponseItems
                    on response.Id equals item.PrescriptionResponseId
                    into responseItems

                from item in responseItems.DefaultIfEmpty()

                where request.Id == requestId &&
                      request.PatientId == patientId

                select new PrescriptionRequestDetailsRowDto
                {
                    RequestId = request.Id,
                    RequestStatus = request.Status,
                    RequestCreatedAt = request.CreatedAt,
                    RequestExpiredAt = request.ExpiredAt,
                    PrescriptionImagePath =
                        request.PrescriptionImagePath,
                    WrittenNote = request.WrittenNote,

                    OfferId =
                        response == null
                            ? null
                            : response.Id,

                    PharmacyId =
                        response == null
                            ? null
                            : response.PharmacyId,

                    PharmacyName =
                        pharmacy == null
                            ? null
                            : pharmacy.Name,

                    Availability =
                        response == null
                            ? null
                            : response.AvailabilityStatus,

                    IsSelected =
                        response == null
                            ? null
                            : response.IsSelected,

                    OfferCreatedAt =
                        response == null
                            ? null
                            : response.CreatedAt,

                    OfferDetails =
                        response == null
                            ? null
                            : response.Details,

                    ItemTotal =
                        item == null || !item.IsAvailable || !item.UnitPrice.HasValue
                            ? 0
                            : item.Quantity * item.UnitPrice.Value
                }
            )
            .ToListAsync(cancellationToken);

            return rows;
        }
        public Task<PrescriptionRequestPageDto> GetHistoryAsync(
    Guid patientId,
    int pageNumber,
    int pageSize,
    CancellationToken cancellationToken = default)
        {
            return GetByPatientIdAsync(
                patientId,
                PrescriptionRequestStatus.Completed,
                pageNumber,
                pageSize,
                cancellationToken);
        }

        public async Task<PrescriptionRequest?> GetForCancellationAsync(
      Guid requestId,
      Guid patientId,
      CancellationToken cancellationToken = default)
        {
            return await _context.PrescriptionRequests
                .Include(x => x.Responses)
                    .ThenInclude(x => x.Pharmacy)
                .SingleOrDefaultAsync(
                    x => x.Id == requestId && x.PatientId == patientId,
                    cancellationToken);
        }

        public Task<PrescriptionRequest?> GetForPatientEditAsync(Guid requestId, Guid patientId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionRequests
                .Include(request => request.Responses)
                .SingleOrDefaultAsync(request => request.Id == requestId && request.PatientId == patientId, cancellationToken);

        public async Task<IReadOnlyList<Pharmacy>> GetOperationalPharmaciesInGovernorateAsync(
            string governorate,
            CancellationToken cancellationToken = default)
        {
            var normalizedGovernorate = governorate.Trim().ToLower();

            return await _context.Pharmacies
                .AsNoTracking()
                .Where(pharmacy =>
                    pharmacy.IsActive &&
                    pharmacy.IsActiveUser &&
                    pharmacy.ApprovalStatus == ApprovalState.Approved &&
                    pharmacy.Governorate.Trim().ToLower() == normalizedGovernorate)
                .ToListAsync(cancellationToken);
        }

        public async Task CancelPendingOffersForPharmacyAsync(Guid pharmacyId, CancellationToken cancellationToken = default)
        {
            var pendingOffers = await _context.PrescriptionResponses
                .Where(response => response.PharmacyId == pharmacyId && response.Status == OfferStatus.Pending)
                .ToListAsync(cancellationToken);

            foreach (var offer in pendingOffers)
                offer.Cancel();
        }

        public async Task<PharmacyRequestPageDto> GetIncomingRequestsAsync(Guid pharmacyId, int pageNumber, int pageSize, DateTime now, CancellationToken cancellationToken = default)
        {
            var query = _context.PrescriptionRequestRecipients
                .AsNoTracking()
                .Where(recipient =>
                    recipient.PharmacyId == pharmacyId &&
                    recipient.PrescriptionRequest.Status == PrescriptionRequestStatus.Open &&
                    recipient.PrescriptionRequest.CreatedAt.AddMinutes(PrescriptionRequest.ExpirationMinutes) > now);

            var totalCount = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(recipient => recipient.DeliveredAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(recipient => new PharmacyRequestListItemDto
                {
                    Id = recipient.PrescriptionRequestId,
                    Status = recipient.PrescriptionRequest.Status,
                    CreatedAt = recipient.PrescriptionRequest.CreatedAt,
                    ExpiresAt = recipient.PrescriptionRequest.CreatedAt.AddMinutes(PrescriptionRequest.ExpirationMinutes),
                    DeliveredAt = recipient.DeliveredAt,
                    SeenAt = recipient.SeenAt,
                    HasPrescriptionImage = recipient.PrescriptionRequest.PrescriptionImagePath != null,
                    HasWrittenNote = recipient.PrescriptionRequest.WrittenNote != null
                })
                .ToListAsync(cancellationToken);

            return new PharmacyRequestPageDto { Items = items, PageNumber = pageNumber, PageSize = pageSize, TotalCount = totalCount };
        }

        public async Task<PrescriptionRequestRecipient?> GetRecipientRequestAsync(Guid requestId, Guid pharmacyId, CancellationToken cancellationToken = default)
        {
            return await _context.PrescriptionRequestRecipients
                .Include(recipient => recipient.PrescriptionRequest)
                .SingleOrDefaultAsync(
                    recipient => recipient.PrescriptionRequestId == requestId && recipient.PharmacyId == pharmacyId,
                    cancellationToken);
        }

        public Task<PrescriptionRequestRecipient?> GetRecipientRequestForOfferAsync(Guid requestId, Guid pharmacyId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionRequestRecipients
                .Include(recipient => recipient.PrescriptionRequest)
                    .ThenInclude(request => request.Responses)
                        .ThenInclude(response => response.Items)
                .SingleOrDefaultAsync(
                    recipient => recipient.PrescriptionRequestId == requestId && recipient.PharmacyId == pharmacyId,
                    cancellationToken);

        public Task<PrescriptionResponse?> GetOfferForPharmacyAsync(Guid offerId, Guid pharmacyId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionResponses
                .Include(response => response.Items)
                .Include(response => response.PrescriptionRequest)
                    .ThenInclude(request => request.Recipients)
                .SingleOrDefaultAsync(
                    response => response.Id == offerId && response.PharmacyId == pharmacyId,
                    cancellationToken);

        public Task<PrescriptionRequest?> GetForImageAsync(Guid requestId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionRequests
                .Include(request => request.Recipients)
                .SingleOrDefaultAsync(request => request.Id == requestId, cancellationToken);

        public async Task<IReadOnlyList<Guid>> GetExpiredOpenRequestIdsAsync(DateTime cutoff, int batchSize, CancellationToken cancellationToken = default) =>
            await _context.PrescriptionRequests
                .AsNoTracking()
                .Where(request => request.Status == PrescriptionRequestStatus.Open && request.CreatedAt <= cutoff)
                .OrderBy(request => request.CreatedAt)
                .Select(request => request.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

        public Task<PrescriptionRequest?> GetForExpirationAsync(Guid requestId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionRequests
                .Include(request => request.Responses)
                .SingleOrDefaultAsync(request => request.Id == requestId, cancellationToken);

        public void AddImageCleanupJob(PrescriptionImageCleanupJob job) =>
            _context.PrescriptionImageCleanupJobs.Add(job);

        public void Remove(PrescriptionRequest request) =>
            _context.PrescriptionRequests.Remove(request);

        public async Task<IReadOnlyList<Guid>> GetPendingImageCleanupJobIdsAsync(DateTimeOffset now, int batchSize, CancellationToken cancellationToken = default) =>
            await _context.PrescriptionImageCleanupJobs
                .AsNoTracking()
                .Where(job => job.CompletedAt == null && job.NextAttemptAt <= now && (job.ProcessingUntil == null || job.ProcessingUntil <= now))
                .OrderBy(job => job.CreatedAt)
                .Select(job => job.Id)
                .Take(batchSize)
                .ToListAsync(cancellationToken);

        public Task<PrescriptionImageCleanupJob?> GetImageCleanupJobAsync(Guid jobId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionImageCleanupJobs.SingleOrDefaultAsync(job => job.Id == jobId, cancellationToken);

        public Task<PrescriptionRequest?> GetOffersForPatientAsync(Guid requestId, Guid patientId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionRequests
                .AsNoTracking()
                .Where(request => request.Id == requestId && request.PatientId == patientId)
                .Include(request => request.Responses)
                    .ThenInclude(response => response.Pharmacy)
                .Include(request => request.Responses)
                    .ThenInclude(response => response.Items)
                .SingleOrDefaultAsync(cancellationToken);

        public Task<PrescriptionRequest?> GetForOfferApprovalAsync(Guid requestId, Guid patientId, CancellationToken cancellationToken = default) =>
            _context.PrescriptionRequests
                .Where(request => request.Id == requestId && request.PatientId == patientId)
                .Include(request => request.Responses)
                    .ThenInclude(response => response.Pharmacy)
                .Include(request => request.Responses)
                    .ThenInclude(response => response.Items)
                .SingleOrDefaultAsync(cancellationToken);
    }

}

