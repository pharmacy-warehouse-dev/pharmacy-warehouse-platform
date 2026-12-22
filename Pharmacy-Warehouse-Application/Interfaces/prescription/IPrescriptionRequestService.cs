using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Patient.prescription;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.prescription
{
    public interface IPrescriptionRequestService
    {
        Task<ServiceResult<PrescriptionRequestCreatedDto>>
       CreateAsync(
           CreatePrescriptionRequestDto request,
           CancellationToken cancellationToken = default);
        Task<ServiceResult<PrescriptionRequestUpdatedDto>> UpdateAsync(Guid requestId, UpdatePrescriptionRequestDto request, CancellationToken cancellationToken = default);
        Task<ServiceResult<PrescriptionRequestPageDto>> GetMineAsync(
      PrescriptionRequestListQuery query,
      CancellationToken cancellationToken = default);

        Task<ServiceResult<PrescriptionRequestDetailsDto>> GetDetailsAsync(
            Guid requestId,
            CancellationToken cancellationToken = default);
        Task<ServiceResult<IReadOnlyList<OfferDto>>> GetOffersAsync(Guid requestId, CancellationToken cancellationToken = default);
        Task<ServiceResult<IReadOnlyList<ApprovedOfferSummaryDto>>> ApproveOffersAsync(Guid requestId, ApproveOffersDto dto, CancellationToken cancellationToken = default);
        Task<ServiceResult<PrescriptionRequestCreatedDto>> CancelAsync(
       Guid requestId,
       CancellationToken cancellationToken = default);

        Task<ServiceResult<PrescriptionRequestPageDto>> GetHistoryAsync(
            PrescriptionRequestListQuery query,
            CancellationToken cancellationToken = default);
    }
}
