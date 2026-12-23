
using Pharmacy_Warehouse_Application.DTO.Auth;
using pharmacy_warehouse_Domain.Enums.UserEnums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pharmacy_Warehouse_Application.DTO.Warehouse
{

    public sealed class AdminWarehouseListQuery
    {
        [EnumDataType(typeof(ApprovalState))]
        public ApprovalState? Status { get; init; } = ApprovalState.Pending;

        [StringLength(100)]
        public string? Governorate { get; init; }

        [StringLength(200)]
        public string? Name { get; init; }

        [StringLength(200)]
        public string? Search { get; init; }

        [Range(1, int.MaxValue)]
        public int PageNumber { get; init; } = 1;

        [Range(1, 100)]
        public int PageSize { get; init; } = 20;
    }

   

   

 
}