using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.Pharmacy.Shortage;

namespace Pharmacy_Warehouse_Application.Interfaces.pharmacy;

public interface IShortageImportService
{
    Task<ServiceResult<ShortageImportResultDto>> ImportExcelAsync(Stream? fileStream, string? fileName, long fileLength, CancellationToken cancellationToken = default);
    Task<ServiceResult<ConfirmShortageImportResultDto>> ConfirmImportAsync(ConfirmShortageImportRequestDto? request, Guid? branchId = null, CancellationToken cancellationToken = default);
}
