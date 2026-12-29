using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.Interfaces.Persistence
{
    // Persistence for the platform drug catalogue. Reads and staged
    // writes only; the unit of work commits.
    public interface IAdminDrugRepository
    {
        Task<(IReadOnlyList<Drug> Items, int TotalCount)> GetPagedAsync(
            string? normalizedSearch,
            string? rawSearch,
            bool? isActive,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

        // Tracked, with active-ingredient links, for update/deactivate.
        Task<Drug?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default);

        Task<bool> ExistsByNameOrBarcodeAsync(
            string normalizedNameAr,
            string normalizedNameEn,
            string? barcode,
            Guid? excludeDrugId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ActiveIngredient>> GetActiveIngredientsByNormalizedNamesAsync(
            IReadOnlyCollection<string> normalizedNames,
            CancellationToken cancellationToken = default);

        Task AddDrugAsync(Drug drug, CancellationToken cancellationToken = default);
        Task AddActiveIngredientAsync(ActiveIngredient ingredient, CancellationToken cancellationToken = default);
    }
}
