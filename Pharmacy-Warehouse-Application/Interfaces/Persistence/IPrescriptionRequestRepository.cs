using Pharmacy_Warehouse_Application.DTO.Patient.prescription;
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

        Task<IReadOnlyList<Pharmacy>> GetOperationalPharmaciesInGovernorateAsync(
            string governorate,
            CancellationToken cancellationToken = default);
    }

}


