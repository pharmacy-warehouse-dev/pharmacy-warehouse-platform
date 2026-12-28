using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    /// <summary>
    /// A drug the platform itself sells, managed by the admin
    /// (POST /api/admin/drugs). It has no relation to WarehouseItem:
    /// those are the warehouses' own drugs, synced by the Local Agent.
    /// The barcode is optional here (nullable), unlike WarehouseItem
    /// where the warehouse's barcode is required.
    /// </summary>
    public sealed class Drug
    {
        private Drug()
        {
        }

        private Drug(
            string nameAr,
            string? nameEn,
            string? barcode,
            string? description,
            decimal quantity,
            DateOnly? expiryDate,
            decimal price,
            decimal discountPercentage)
        {
            Id = Guid.NewGuid();
            IsActive = true;
            CreatedAt = DateTime.UtcNow;
            ApplyValues(nameAr, nameEn, barcode, description,
                quantity, expiryDate, price, discountPercentage);
        }

        public Guid Id { get; private set; }

        // Arabic trade name: always required.
        public string NameAr { get; private set; } = null!;

        // English trade name: may be left empty.
        public string? NameEn { get; private set; }

        public string NormalizedNameAr { get; private set; } = null!;

        public string NormalizedNameEn { get; private set; } = string.Empty;

        // Optional for platform drugs.
        public string? Barcode { get; private set; }

        public string? Description { get; private set; }

        public decimal Quantity { get; private set; }

        public DateOnly? ExpiryDate { get; private set; }

        public decimal Price { get; private set; }

        public decimal DiscountPercentage { get; private set; }

        public bool IsActive { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; private set; }

        public ICollection<DrugActiveIngredient> DrugActiveIngredients { get; private set; }
            = new List<DrugActiveIngredient>();

        public static Drug Create(
            string nameAr,
            string? nameEn = null,
            string? barcode = null,
            string? description = null,
            decimal quantity = 0,
            DateOnly? expiryDate = null,
            decimal price = 0,
            decimal discountPercentage = 0)
            => new(nameAr, nameEn, barcode, description,
                quantity, expiryDate, price, discountPercentage);

        public void UpdateDetails(
            string nameAr,
            string? nameEn,
            string? barcode,
            string? description,
            decimal quantity,
            DateOnly? expiryDate,
            decimal price,
            decimal discountPercentage)
        {
            ApplyValues(nameAr, nameEn, barcode, description,
                quantity, expiryDate, price, discountPercentage);
            UpdatedAt = DateTime.UtcNow;
        }

        // Active ingredient is optional: a drug may have none.
        public void AddActiveIngredient(ActiveIngredient ingredient, string? note = null)
        {
            ArgumentNullException.ThrowIfNull(ingredient);

            if (DrugActiveIngredients.Any(x =>
                    x.ActiveIngredientId == ingredient.Id ||
                    (x.ActiveIngredient is not null &&
                     x.ActiveIngredient.NormalizedName == ingredient.NormalizedName)))
            {
                throw new InvalidOperationException(
                    "This active ingredient is already assigned to the drug.");
            }

            DrugActiveIngredients.Add(
                new DrugActiveIngredient(Id, ingredient.Id, note, ingredient));

            UpdatedAt = DateTime.UtcNow;
        }

        public void ClearActiveIngredients()
        {
            DrugActiveIngredients.Clear();
            UpdatedAt = DateTime.UtcNow;
        }

        public void Activate(Drug drug)
        {
            if (drug.IsActive)
            {
                throw new InvalidOperationException(
                   "this drug is already is active.");
            }
            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        // Deactivated drugs leave new search results; nothing is
        // deleted, so old orders keep their reference.
        public void Deactivate(Drug drug)
        {
            if (!drug.IsActive)
            {
                throw new InvalidOperationException(
                   "this drug is already is inactive.");
            }
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public decimal GetNetPrice()
            => Math.Round(
                Price * (1m - DiscountPercentage / 100m),
                2,
                MidpointRounding.AwayFromZero);

        public bool MatchesSearchTerm(string? term)
        {
            var normalized = ActiveIngredient.Normalize(term);

            if (normalized.Length == 0)
                return false;

            return NormalizedNameAr.Contains(normalized)
                || NormalizedNameEn.Contains(normalized)
                || (Barcode is not null &&
                    Barcode.Contains(term!.Trim(), StringComparison.OrdinalIgnoreCase))
                || DrugActiveIngredients.Any(x =>
                    x.ActiveIngredient is not null &&
                    x.ActiveIngredient.NormalizedName.Contains(normalized));
        }

        private void ApplyValues(
            string nameAr,
            string? nameEn,
            string? barcode,
            string? description,
            decimal quantity,
            DateOnly? expiryDate,
            decimal price,
            decimal discountPercentage)
        {
            if (quantity < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(quantity), "Quantity cannot be negative.");

            if (price < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(price), "Price cannot be negative.");

            if (discountPercentage < 0 || discountPercentage > 100)
                throw new ArgumentOutOfRangeException(
                    nameof(discountPercentage),
                    "Discount percentage must be between 0 and 100.");

            NameAr = ValidateRequired(nameAr, 300, nameof(nameAr));
            NameEn = NormalizeOptional(nameEn, 300, nameof(nameEn));
            NormalizedNameAr = ActiveIngredient.Normalize(NameAr);
            NormalizedNameEn = ActiveIngredient.Normalize(NameEn);
            Barcode = NormalizeOptional(barcode, 64, nameof(barcode));
            Description = NormalizeOptional(description, 4000, nameof(description));
            Quantity = quantity;
            ExpiryDate = expiryDate;
            Price = price;
            DiscountPercentage = discountPercentage;
        }

        private static string ValidateRequired(string value, int maxLength, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value is required.", paramName);

            var trimmed = value.Trim();

            if (trimmed.Length > maxLength)
                throw new ArgumentException(
                    $"Value cannot exceed {maxLength} characters.",
                    paramName);

            return trimmed;
        }

        private static string? NormalizeOptional(string? value, int maxLength, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var trimmed = value.Trim();

            if (trimmed.Length > maxLength)
                throw new ArgumentException(
                    $"Value cannot exceed {maxLength} characters.",
                    paramName);

            return trimmed;
        }
    }
}
