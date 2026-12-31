using pharmacy_warehouse_Domain.Enums.orderenums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.pharmacy_searchdtos
{
    public sealed class PharmacyOfferDto
    {
        public Guid WarehouseItemId { get; init; }
        public string Barcode { get; init; } = string.Empty;
        public string NameAr { get; init; } = string.Empty;
        public string? NameEn { get; init; }
        public string? UnitName { get; init; }

        public Guid WarehouseId { get; init; }
        public string WarehouseName { get; init; } = string.Empty;
        public double DistanceKm { get; init; }

        public PaymentTerm PaymentTerm { get; init; }

        // Price before any discount.
        public decimal ListPrice { get; init; }

        // The warehouse payment-term (tier) discount only. The item
        // discount below is reported for information and is not
        // summed with it or applied to the price.
        public decimal DiscountPercentage { get; init; }
        public decimal ItemDiscountPercentage { get; init; }
        public decimal PaymentTermDiscountPercentage { get; init; }

        // Price after discount.
        public decimal NetPrice { get; init; }

        public decimal AvailableQuantity { get; init; }
        public DateOnly? ExpiryDate { get; init; }
    }
}
