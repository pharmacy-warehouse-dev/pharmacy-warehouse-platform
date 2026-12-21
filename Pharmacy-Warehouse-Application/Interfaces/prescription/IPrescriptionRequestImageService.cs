using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.DTO.shared;

namespace Pharmacy_Warehouse_Application.Interfaces.prescription;

public interface IPrescriptionRequestImageService
{
    Task<ServiceResult<StoredFileDto>> GetAsync(Guid requestId, CancellationToken cancellationToken = default);
}
