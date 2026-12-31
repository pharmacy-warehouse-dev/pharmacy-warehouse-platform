using pharmacy_warehouse_Domain.Enums.orderenums;
using pharmacy_warehouse_Domain.Enums.returnenum;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.retunsdto
{

    public sealed class CreateReturnRequestDto
    {
        [Required, StringLength(1000, MinimumLength = 1)]
        public string Reason { get; init; } = string.Empty;

        [Required, MinLength(1)]
        public IReadOnlyList<CreateReturnItemDto> Items { get; init; } = Array.Empty<CreateReturnItemDto>();
    }

    public sealed class CreateReturnItemDto
    {
        [Required] public Guid OrderItemId { get; init; }
        [Range(1, int.MaxValue)] public int Quantity { get; init; }
    }

    public sealed class RejectReturnDto
    {
        [Required, StringLength(1000, MinimumLength = 1)]
        public string Reason { get; init; } = string.Empty;
    }

    public sealed class ReturnListQuery
    {
        public ReturnStatus? Status { get; init; }
        public Guid? WarehouseId { get; init; }
        public Guid? PharmacyId { get; init; }
        public Guid? OrderId { get; init; }
        public DateTime? DateFrom { get; init; }
        public DateTime? DateTo { get; init; }
        [Range(1, int.MaxValue)] public int PageNumber { get; init; } = 1;
        [Range(1, 100)] public int PageSize { get; init; } = 20;
    }

    public sealed record ReturnItemDto(Guid Id, Guid OrderItemId, string Barcode, string NameAr,
        string? NameEn, int Quantity, decimal UnitPrice, decimal LineTotal);

    public sealed class ReturnDto
    {
        public Guid Id { get; init; }
        public Guid OrderId { get; init; }
        public string OrderNumber { get; init; }
        public Guid PharmacyId { get; init; }
        public string PharmacyName { get; init; }
        public Guid? BranchId { get; init; }
        public Guid WarehouseId { get; init; }
        public string WarehouseName { get; init; }
        public string Reason { get; init; }
        public ReturnStatus Status { get; init; }
        public decimal ReturnAmount { get; init; }
        public DateTime ResponseDueAt { get; init; }
        public DateTime? RespondedAt { get; init; }
        public string? RejectionReason { get; init; }
        public DateTime CreatedAt { get; init; }
        public bool IsOverdue { get; init; }
        public IReadOnlyList<ReturnItemDto> Items { get; init; }
    }

    public sealed class CreateRatingDto
    {
        [Range(1, 5)] public int DeliverySpeed { get; init; }
        [Range(1, 5)] public int QuantityAccuracy { get; init; }
        [Range(1, 5)] public int Price { get; init; }
        [StringLength(1000)] public string? Comment { get; init; }
    }

    public sealed class RatingListQuery
    {
        public DateTime? DateFrom { get; init; }
        public DateTime? DateTo { get; init; }
        [Range(1, 5)] public decimal? MinimumRating { get; init; }
        public Guid? PharmacyId { get; init; }
        [Range(1, int.MaxValue)] public int PageNumber { get; init; } = 1;
        [Range(1, 100)] public int PageSize { get; init; } = 20;
    }

    public sealed class RatingDto
    {
        public Guid Id { get; init; }
        public Guid OrderId { get; init; }
        public string OrderNumber { get; init; }
        public Guid PharmacyId { get; init; }
        public string PharmacyName { get; init; }
        public int DeliverySpeed { get; init; }
        public int QuantityAccuracy { get; init; }
        public int Price { get; init; }
        public decimal AverageRating { get; init; }
        public string? Comment { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    public sealed record WarehouseRatingsDto(int TotalRatings, decimal AverageDeliverySpeed,
        decimal AverageQuantityAccuracy, decimal AveragePrice, decimal OverallAverage,
        DTO.shared.PagedResponse<RatingDto> Ratings);

    public sealed class CommissionListQuery
    {
        public Guid? WarehouseId { get; init; }
        public Guid? OrderId { get; init; }
        public CommissionStatus? Status { get; init; }
        public DateTime? DateFrom { get; init; }
        public DateTime? DateTo { get; init; }
        [Range(1, int.MaxValue)] public int PageNumber { get; init; } = 1;
        [Range(1, 100)] public int PageSize { get; init; } = 20;
    }

    public sealed class CommissionDto
    {
        public Guid Id { get; init; }
        public Guid OrderId { get; init; }
        public string OrderNumber { get; init; }
        public Guid WarehouseId { get; init; }
        public string WarehouseName { get; init; }
        public decimal OrderAmount { get; init; }
        public decimal DiscountAmount { get; init; }
        public decimal ReturnAmount { get; init; }
        public decimal NetAmount { get; init; }
        public decimal CommissionRate { get; init; }
        public decimal CommissionAmount { get; init; }
        public CommissionStatus Status { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime UpdatedAt { get; init; }
    }

    public sealed class ReportQuery
    {
        public DateTime? DateFrom { get; init; }
        public DateTime? DateTo { get; init; }
        public Guid? WarehouseId { get; init; }
        public OrderStatus? OrderStatus { get; init; }
        public string? GroupBy { get; init; }
        public string? Format { get; init; }
    }

    public sealed record ReportGroupDto(string Key, int TotalOrders, int CompletedOrders,
        decimal GrossSales, decimal Discounts, decimal ApprovedReturns, decimal NetSales);

    public sealed record ItemMovementDto(string Barcode, string NameAr, string? NameEn,
        int SoldQuantity, int ReturnedQuantity, int NetQuantity, decimal NetAmount);

    public sealed class SalesReportDto
    {
        public DateTime? DateFrom { get; init; }
        public DateTime? DateTo { get; init; }
        public int TotalOrders { get; init; }
        public int CompletedOrders { get; init; }
        public int RejectedOrders { get; init; }
        public int CanceledOrders { get; init; }
        public int PendingOrders { get; init; }
        public decimal GrossSales { get; init; }
        public decimal Discounts { get; init; }
        public decimal ApprovedReturns { get; init; }
        public decimal NetSales { get; init; }
        public IReadOnlyList<ReportGroupDto> Groups { get; init; }
        public IReadOnlyList<ItemMovementDto> ItemMovement { get; init; }
    }

    public sealed record ReportFileDto(byte[] Content, string ContentType, string FileName);

}
