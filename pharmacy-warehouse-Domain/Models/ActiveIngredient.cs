
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    public sealed class ActiveIngredient
    {
        private ActiveIngredient()
        {
        }

        private ActiveIngredient(string name)
        {
            Id = Guid.NewGuid();
            Name = ValidateName(name);
            NormalizedName = Normalize(Name);
            CreatedAt = DateTime.UtcNow;
        }

        public Guid Id { get; private set; }

        public string Name { get; private set; } = null!;

        // Used for de-duplication and search. Put a unique index on it.
        public string NormalizedName { get; private set; } = null!;

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; private set; }

        public ICollection<DrugActiveIngredient> DrugActiveIngredients { get; private set; }
            = new List<DrugActiveIngredient>();

        public static ActiveIngredient Create(string name)
            => new(name);

        public void Rename(string name)
        {
            Name = ValidateName(name);
            NormalizedName = Normalize(Name);
            UpdatedAt = DateTime.UtcNow;
        }

        public static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var normalized = value.Trim()
                .Replace('إ', 'ا')
                .Replace('أ', 'ا')
                .Replace('آ', 'ا')
                .Replace('ة', 'ه')
                .Replace('ى', 'ي')
                .ToLowerInvariant();

            return Regex.Replace(normalized, @"\s+", " ");
        }

        private static string ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Active ingredient name is required.", nameof(name));

            var trimmed = name.Trim();

            if (trimmed.Length > 300)
                throw new ArgumentException(
                    "Active ingredient name cannot exceed 300 characters.",
                    nameof(name));

            return trimmed;
        }
    }
}
