using Microsoft.Extensions.Logging;
using Pharmacy_Warehouse_Application.Common;
using Pharmacy_Warehouse_Application.Interfaces.imagestorage;
using Pharmacy_Warehouse_Application.Interfaces.Persistence;
using Pharmacy_Warehouse_Application.Interfaces.prescription;
using pharmacy_warehouse_Domain.Enums.prescriptionenums;
using pharmacy_warehouse_Domain.Models;

namespace Pharmacy_Warehouse_Application.Services;

public sealed class PrescriptionRequestExpirationService : IPrescriptionRequestExpirationService
{
    private const int BatchSize = 100;
    private static readonly TimeSpan ImageCleanupClaimDuration = TimeSpan.FromMinutes(2);

    private readonly IPrescriptionRequestRepository _requestRepository;
    private readonly ICancellableUnitOfWork _unitOfWork;
    private readonly IImageStorageService _imageStorage;
    private readonly ILogger<PrescriptionRequestExpirationService> _logger;

    public PrescriptionRequestExpirationService(
        IPrescriptionRequestRepository requestRepository,
        ICancellableUnitOfWork unitOfWork,
        IImageStorageService imageStorage,
        ILogger<PrescriptionRequestExpirationService> logger)
    {
        _requestRepository = requestRepository;
        _unitOfWork = unitOfWork;
        _imageStorage = imageStorage;
        _logger = logger;
    }

    public Task<IReadOnlyList<Guid>> GetExpiredRequestIdsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-PrescriptionRequest.ExpirationMinutes);
        return _requestRepository.GetExpiredOpenRequestIdsAsync(cutoff, BatchSize, cancellationToken);
    }

    public async Task ExpireRequestAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(async transactionCancellationToken =>
            {
                var request = await _requestRepository.GetForExpirationAsync(requestId, transactionCancellationToken);
                var now = DateTime.UtcNow;

                if (request is null || request.Status != PrescriptionRequestStatus.Open || !request.IsExpired(now))
                    return;

                if (request.Responses.Count == 0)
                {
                    if (!string.IsNullOrWhiteSpace(request.PrescriptionImagePath))
                        _requestRepository.AddImageCleanupJob(PrescriptionImageCleanupJob.Create(request.PrescriptionImagePath));

                    _requestRepository.Remove(request);
                }
                else
                {
                    request.ExpireIfNeeded(now);
                    foreach (var response in request.Responses.Where(response => response.Status == OfferStatus.Pending))
                        response.Cancel();
                }

                await _unitOfWork.SaveChangesAsync(transactionCancellationToken);
            }, cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            _logger.LogInformation("Prescription request {RequestId} changed while expiration was being processed; it will be checked again.", requestId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to expire prescription request {RequestId}.", requestId);
        }
    }

    public Task<IReadOnlyList<Guid>> GetPendingImageCleanupJobIdsAsync(CancellationToken cancellationToken = default) =>
        _requestRepository.GetPendingImageCleanupJobIdsAsync(DateTimeOffset.UtcNow, BatchSize, cancellationToken);

    public async Task ProcessImageCleanupJobAsync(Guid jobId, CancellationToken cancellationToken = default)
    {
        var job = await _requestRepository.GetImageCleanupJobAsync(jobId, cancellationToken);
        if (job is null || !job.TryClaim(DateTimeOffset.UtcNow, ImageCleanupClaimDuration))
            return;

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return;
        }

        try
        {
            await _imageStorage.DeleteAsync(job.StorageKey, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var attempt = job.AttemptCount + 1;
            var retryDelay = TimeSpan.FromSeconds(Math.Min(3600, Math.Pow(2, Math.Min(attempt, 10)) * 10));
            job.MarkFailed(exception.Message, DateTimeOffset.UtcNow, retryDelay);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _logger.LogWarning(exception, "Prescription image cleanup job {JobId} failed. Retry after {RetryDelay}.", jobId, retryDelay);
            return;
        }

        job.MarkCompleted(DateTimeOffset.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
