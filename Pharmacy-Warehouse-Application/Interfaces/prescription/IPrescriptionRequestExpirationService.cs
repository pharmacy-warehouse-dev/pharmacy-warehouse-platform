namespace Pharmacy_Warehouse_Application.Interfaces.prescription;

public interface IPrescriptionRequestExpirationService
{
    Task<IReadOnlyList<Guid>> GetExpiredRequestIdsAsync(CancellationToken cancellationToken = default);
    Task ExpireRequestAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Guid>> GetPendingImageCleanupJobIdsAsync(CancellationToken cancellationToken = default);
    Task ProcessImageCleanupJobAsync(Guid jobId, CancellationToken cancellationToken = default);
}
