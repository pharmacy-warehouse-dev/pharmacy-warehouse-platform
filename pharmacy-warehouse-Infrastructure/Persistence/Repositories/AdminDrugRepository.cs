using Microsoft.EntityFrameworkCore;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using pharmacy_warehouse_Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Infrastructure.Persistence.Repositories
{

    public sealed class AdminDrugRepository : IAdminDrugRepository
    {
        private readonly ApplicationDbContext _db;

        public AdminDrugRepository(ApplicationDbContext db) => _db = db;

        public async Task<(IReadOnlyList<Drug> Items, int TotalCount)> GetPagedAsync(
            string? normalizedSearch,
            string? rawSearch,
            bool? isActive,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var query = _db.Drugs.AsNoTracking();

            if (isActive.HasValue)
                query = query.Where(x => x.IsActive == isActive.Value);

            if (!string.IsNullOrEmpty(normalizedSearch))
            {
                query = query.Where(x =>
                    x.NormalizedNameAr.Contains(normalizedSearch)
                    || x.NormalizedNameEn.Contains(normalizedSearch)
                    || (x.Barcode != null && rawSearch != null
                        && x.Barcode.Contains(rawSearch))
                    || x.DrugActiveIngredients.Any(link =>
                        link.ActiveIngredient.NormalizedName.Contains(normalizedSearch)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .Include(x => x.DrugActiveIngredients)
                    .ThenInclude(x => x.ActiveIngredient)
                .OrderBy(x => x.NameAr)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public Task<Drug?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
            => _db.Drugs
                .Include(x => x.DrugActiveIngredients)
                    .ThenInclude(x => x.ActiveIngredient)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<bool> ExistsByNameOrBarcodeAsync(
            string normalizedNameAr,
            string normalizedNameEn,
            string? barcode,
            Guid? excludeDrugId,
            CancellationToken cancellationToken = default)
            => _db.Drugs.AnyAsync(
                x => (excludeDrugId == null || x.Id != excludeDrugId.Value)
                     && ((x.NormalizedNameAr == normalizedNameAr
                          && x.NormalizedNameEn == normalizedNameEn)
                         || (barcode != null && x.Barcode == barcode)),
                cancellationToken);

        public async Task<IReadOnlyList<ActiveIngredient>>
            GetActiveIngredientsByNormalizedNamesAsync(
                IReadOnlyCollection<string> normalizedNames,
                CancellationToken cancellationToken = default)
            => await _db.ActiveIngredients
                .Where(x => normalizedNames.Contains(x.NormalizedName))
                .ToListAsync(cancellationToken);

        public async Task AddDrugAsync(
            Drug drug, CancellationToken cancellationToken = default)
            => await _db.Drugs.AddAsync(drug, cancellationToken);

        public async Task AddActiveIngredientAsync(
            ActiveIngredient ingredient, CancellationToken cancellationToken = default)
            => await _db.ActiveIngredients.AddAsync(ingredient, cancellationToken);
    }
}

