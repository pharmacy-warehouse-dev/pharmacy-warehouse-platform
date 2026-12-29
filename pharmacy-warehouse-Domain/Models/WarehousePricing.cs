using pharmacy_warehouse_Domain.Enums.orderenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace pharmacy_warehouse_Domain.Models
{
    // Payment-method discounts belong to the warehouse, not the item.
    // Cash has 12 tiers stepping 1%: tier N means N% cash discount.
    // A null credit discount means the warehouse does not offer
    // that credit term.
    public sealed class WarehousePricing
    {
        private WarehousePricing()
        {
        }

        private WarehousePricing(
            Guid id,
            Guid warehouseId,
            int cashTier,
            decimal? credit15DiscountPercentage,
            decimal? credit30DiscountPercentage,
            decimal? credit45DiscountPercentage,
            decimal? credit60DiscountPercentage)
        {
            if (id == Guid.Empty)
                throw new ArgumentException(
                    "Pricing id is required.", nameof(id));

            if (warehouseId == Guid.Empty)
                throw new ArgumentException(
                    "Warehouse id is required.", nameof(warehouseId));

            Id = id;
            WarehouseId = warehouseId;
            Apply(
                cashTier,
                credit15DiscountPercentage,
                credit30DiscountPercentage,
                credit45DiscountPercentage,
                credit60DiscountPercentage);
            CreatedAt = DateTime.UtcNow;
        }

        public Guid Id { get; private set; }
        public Guid WarehouseId { get; private set; }
        public Warehouse Warehouse { get; private set; } = null!;

        // 1..12, and the tier number is the cash discount percentage.
        public int CashTier { get; private set; }

        public decimal? Credit15DiscountPercentage { get; private set; }
        public decimal? Credit30DiscountPercentage { get; private set; }
        public decimal? Credit45DiscountPercentage { get; private set; }
        public decimal? Credit60DiscountPercentage { get; private set; }

        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }

        public static WarehousePricing Create(
            Guid warehouseId,
            int cashTier,
            decimal? credit15DiscountPercentage = null,
            decimal? credit30DiscountPercentage = null,
            decimal? credit45DiscountPercentage = null,
            decimal? credit60DiscountPercentage = null)
            => new(
                Guid.NewGuid(),
                warehouseId,
                cashTier,
                credit15DiscountPercentage,
                credit30DiscountPercentage,
                credit45DiscountPercentage,
                credit60DiscountPercentage);

        public void Update(
            int cashTier,
            decimal? credit15DiscountPercentage,
            decimal? credit30DiscountPercentage,
            decimal? credit45DiscountPercentage,
            decimal? credit60DiscountPercentage)
        {
            Apply(
                cashTier,
                credit15DiscountPercentage,
                credit30DiscountPercentage,
                credit45DiscountPercentage,
                credit60DiscountPercentage);
            UpdatedAt = DateTime.UtcNow;
        }

        public decimal CashDiscountPercentage => CashTier;

        // Null when the warehouse does not offer this term.
        public decimal? GetDiscountPercentage(PaymentTerm term)
            => term switch
            {
                PaymentTerm.Cash => CashDiscountPercentage,
                PaymentTerm.Credit15 => Credit15DiscountPercentage,
                PaymentTerm.Credit30 => Credit30DiscountPercentage,
                PaymentTerm.Credit45 => Credit45DiscountPercentage,
                PaymentTerm.Credit60 => Credit60DiscountPercentage,
                _ => null
            };

        public bool OffersTerm(PaymentTerm term)
            => GetDiscountPercentage(term).HasValue;

        private void Apply(
            int cashTier,
            decimal? credit15,
            decimal? credit30,
            decimal? credit45,
            decimal? credit60)
        {
            if (cashTier is < 1 or > 12)
                throw new ArgumentOutOfRangeException(
                    nameof(cashTier), "Cash tier must be between 1 and 12.");

            ValidateDiscount(credit15, nameof(credit15));
            ValidateDiscount(credit30, nameof(credit30));
            ValidateDiscount(credit45, nameof(credit45));
            ValidateDiscount(credit60, nameof(credit60));

            CashTier = cashTier;
            Credit15DiscountPercentage = credit15;
            Credit30DiscountPercentage = credit30;
            Credit45DiscountPercentage = credit45;
            Credit60DiscountPercentage = credit60;
        }

        private static void ValidateDiscount(decimal? value, string name)
        {
            if (value is < 0 or > 100)
                throw new ArgumentOutOfRangeException(
                    name, "Discount percentage must be between 0 and 100.");
        }
    }
}
