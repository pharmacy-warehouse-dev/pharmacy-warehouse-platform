using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.pharmacy_searchdtos;
using Pharmacy_Warehouse_Application.DTO.shared;
using pharmacy_warehouse_Domain.Enums.orderenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy
{
    public interface IPharmacySearchService
    {
        Task<ServiceResult<PagedResponse<PharmacyOfferDto>>> SearchAsync(
            ClaimsPrincipal principal,
            PharmacySearchQuery query,
            CancellationToken cancellationToken = default);

        // All offers for the same item (matched by barcode across
        // warehouses) from covering warehouses, in distribution
        // order: highest discount, lowest price, nearest.
        Task<ServiceResult<IReadOnlyList<PharmacyOfferDto>>> GetOffersAsync(
            ClaimsPrincipal principal,
            Guid warehouseItemId,
            PaymentTerm paymentTerm,
            CancellationToken cancellationToken = default);
    }
}
