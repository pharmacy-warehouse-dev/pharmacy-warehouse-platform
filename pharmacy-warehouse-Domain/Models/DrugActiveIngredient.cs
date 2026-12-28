using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    // Join entity: a drug can have many active ingredients,
    // and one active ingredient can appear on many drugs.
    // Composite key in EF: (DrugId, ActiveIngredientId).
    public sealed class DrugActiveIngredient
    {
        private DrugActiveIngredient()
        {
        }

        internal DrugActiveIngredient(
            Guid drugId,
            Guid activeIngredientId,
            string? note,
            ActiveIngredient? activeIngredient = null)
        {
            if (drugId == Guid.Empty)
                throw new ArgumentException("Drug id is required.", nameof(drugId));

            if (activeIngredientId == Guid.Empty)
                throw new ArgumentException(
                    "Active ingredient id is required.",
                    nameof(activeIngredientId));

            DrugId = drugId;
            ActiveIngredientId = activeIngredientId;
            Note = NormalizeOptional(note, 1000, nameof(note));
            ActiveIngredient = activeIngredient!;
            CreatedAt = DateTime.UtcNow;
        }

        public Guid DrugId { get; private set; }

        public Drug Drug { get; private set; } = null!;

        public Guid ActiveIngredientId { get; private set; }

        public ActiveIngredient ActiveIngredient { get; private set; } = null!;

        // The note that sits beside the active-ingredient field.
        public string? Note { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public void UpdateNote(string? note)
            => Note = NormalizeOptional(note, 1000, nameof(note));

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
