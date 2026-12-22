using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;

namespace Pharmacy_Warehouse_Application.Interfaces.prescription;

public interface IPharmacyPrescriptionRequestService
{
    Task<ServiceResult<PharmacyRequestPageDto>> GetIncomingAsync(PharmacyRequestListQuery query, CancellationToken cancellationToken = default);
    Task<ServiceResult<PharmacyRequestDetailsDto>> GetDetailsAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<ServiceResult<OfferDto>> CreateOfferAsync(Guid requestId, CreateOfferDto offer, CancellationToken cancellationToken = default);
    Task<ServiceResult<OfferDto>> UpdateOfferAsync(Guid offerId, CreateOfferDto offer, CancellationToken cancellationToken = default);
}
