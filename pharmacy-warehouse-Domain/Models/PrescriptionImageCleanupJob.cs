namespace pharmacy_warehouse_Domain.Models;

public sealed class PrescriptionImageCleanupJob
{
    private PrescriptionImageCleanupJob()
    {
    }

    private PrescriptionImageCleanupJob(string storageKey, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new ArgumentException("Image storage key is required.", nameof(storageKey));

        Id = Guid.NewGuid();
        StorageKey = storageKey.Trim();
        CreatedAt = createdAt;
        NextAttemptAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset NextAttemptAt { get; private set; }
    public DateTimeOffset? LastAttemptAt { get; private set; }
    public DateTimeOffset? ProcessingUntil { get; private set; }
    public string? LastError { get; private set; }

    public static PrescriptionImageCleanupJob Create(string storageKey, DateTimeOffset? createdAt = null) =>
        new(storageKey, createdAt ?? DateTimeOffset.UtcNow);

    public bool TryClaim(DateTimeOffset now, TimeSpan lockDuration)
    {
        if (CompletedAt is not null || NextAttemptAt > now || ProcessingUntil > now)
            return false;

        ProcessingUntil = now.Add(lockDuration);
        LastAttemptAt = now;
        return true;
    }

    public void MarkCompleted(DateTimeOffset completedAt)
    {
        if (CompletedAt is not null)
            return;

        CompletedAt = completedAt;
        ProcessingUntil = null;
        LastError = null;
    }

    public void MarkFailed(string error, DateTimeOffset now, TimeSpan retryDelay)
    {
        AttemptCount++;
        LastAttemptAt = now;
        NextAttemptAt = now.Add(retryDelay);
        ProcessingUntil = null;
        LastError = error.Length <= 2000 ? error : error[..2000];
    }
}
