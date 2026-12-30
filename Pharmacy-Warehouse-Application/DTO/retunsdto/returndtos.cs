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

    public sealed record ReturnDto(Guid Id, Guid OrderId, string OrderNumber, Guid PharmacyId,
        string PharmacyName, Guid? BranchId, Guid WarehouseId, string WarehouseName,
        string Reason, ReturnStatus Status, decimal ReturnAmount, DateTime ResponseDueAt,
        DateTime? RespondedAt, string? RejectionReason, DateTime CreatedAt, bool IsOverdue,
        IReadOnlyList<ReturnItemDto> Items);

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

    public sealed record RatingDto(Guid Id, Guid OrderId, string OrderNumber, Guid PharmacyId,
        string PharmacyName, int DeliverySpeed, int QuantityAccuracy, int Price,
        decimal AverageRating, string? Comment, DateTime CreatedAt);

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

    public sealed record CommissionDto(Guid Id, Guid OrderId, string OrderNumber, Guid WarehouseId,
        string WarehouseName, decimal OrderAmount, decimal DiscountAmount, decimal ReturnAmount,
        decimal NetAmount, decimal CommissionRate, decimal CommissionAmount,
        CommissionStatus Status, DateTime CreatedAt, DateTime UpdatedAt);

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

    public sealed record SalesReportDto(DateTime? DateFrom, DateTime? DateTo, int TotalOrders,
        int CompletedOrders, int RejectedOrders, int CanceledOrders, int PendingOrders,
        decimal GrossSales, decimal Discounts, decimal ApprovedReturns, decimal NetSales,
        IReadOnlyList<ReportGroupDto> Groups, IReadOnlyList<ItemMovementDto> ItemMovement);

    public sealed record ReportFileDto(byte[] Content, string ContentType, string FileName);

}
