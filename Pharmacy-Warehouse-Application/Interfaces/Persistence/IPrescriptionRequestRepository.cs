using Pharmacy_Warehouse_Application.DTO.Patient.prescription;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{

    public interface IPrescriptionRequestRepository
    {
        Task AddAsync(
            PrescriptionRequest request,
            CancellationToken cancellationToken = default);

        Task AddResponseAsync(
            PrescriptionResponse response,
            CancellationToken cancellationToken = default);

        void AddResponseItems(IEnumerable<PrescriptionResponseItem> items);

        Task<PrescriptionRequestPageDto> GetByPatientIdAsync(
            Guid patientId,
            PrescriptionRequestStatus? status,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<PrescriptionRequestDetailsRowDto>>
       GetDetailsRowsAsync(
           Guid requestId,
           Guid patientId,
           CancellationToken cancellationToken = default);
        Task<PrescriptionRequestPageDto> GetHistoryAsync(
       Guid patientId,
       int pageNumber,
       int pageSize,
       CancellationToken cancellationToken = default);

        Task<PrescriptionRequest?> GetForCancellationAsync(
      Guid requestId,
      Guid patientId,
      CancellationToken cancellationToken = default);

        Task<PrescriptionRequest?> GetForPatientEditAsync(Guid requestId, Guid patientId, CancellationToken cancellationToken = default);
        Task<PrescriptionRequest?> GetOffersForPatientAsync(Guid requestId, Guid patientId, CancellationToken cancellationToken = default);

        Task<PrescriptionRequest?> GetForOfferApprovalAsync(Guid requestId, Guid patientId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Pharmacy>> GetOperationalPharmaciesInGovernorateAsync(
            string governorate,
            CancellationToken cancellationToken = default);

        Task<PharmacyRequestPageDto> GetIncomingRequestsAsync(Guid pharmacyId, int pageNumber, int pageSize, DateTime now, CancellationToken cancellationToken = default);

        Task<PrescriptionRequestRecipient?> GetRecipientRequestAsync(Guid requestId, Guid pharmacyId, CancellationToken cancellationToken = default);

        Task<PrescriptionRequestRecipient?> GetRecipientRequestForOfferAsync(Guid requestId, Guid pharmacyId, CancellationToken cancellationToken = default);

        Task<PrescriptionResponse?> GetOfferForPharmacyAsync(Guid offerId, Guid pharmacyId, CancellationToken cancellationToken = default);
        Task CancelPendingOffersForPharmacyAsync(Guid pharmacyId, CancellationToken cancellationToken = default);
        Task<PrescriptionRequest?> GetForImageAsync(Guid requestId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Guid>> GetExpiredOpenRequestIdsAsync(DateTime cutoff, int batchSize, CancellationToken cancellationToken = default);
        Task<PrescriptionRequest?> GetForExpirationAsync(Guid requestId, CancellationToken cancellationToken = default);
        void AddImageCleanupJob(PrescriptionImageCleanupJob job);
        void Remove(PrescriptionRequest request);
        Task<IReadOnlyList<Guid>> GetPendingImageCleanupJobIdsAsync(DateTimeOffset now, int batchSize, CancellationToken cancellationToken = default);
        Task<PrescriptionImageCleanupJob?> GetImageCleanupJobAsync(Guid jobId, CancellationToken cancellationToken = default);
    }

}


