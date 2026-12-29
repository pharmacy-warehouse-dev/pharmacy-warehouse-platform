using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy;

public interface IPharmacyCartService
{
    Task<ServiceResult<CartDto>> GetCartAsync(Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<CartDto>> AddItemAsync(AddCartItemDto request, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<CartDto>> UpdateItemAsync(Guid itemId, UpdateCartItemDto request, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<CartDto>> RemoveItemAsync(Guid itemId, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<CartDto>> ClearCartAsync(Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<CartCheckDto>> DistributeAsync(CartPaymentTermRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<CartCheckDto>> CheckAsync(CartPaymentTermRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default);
}
