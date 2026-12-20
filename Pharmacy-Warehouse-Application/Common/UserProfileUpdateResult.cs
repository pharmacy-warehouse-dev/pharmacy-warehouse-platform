namespace Pharmacy_Warehouse_Application.Common;

public enum UserProfileUpdateFailure
{
    None,
    DuplicateEmail,
    DuplicatePhone,
    Validation
}

public sealed class UserProfileUpdateResult
{
    private UserProfileUpdateResult(
        UserProfileUpdateFailure failure,
        Dictionary<string, string[]>? errors = null)
    {
        Failure = failure;
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public bool Succeeded => Failure == UserProfileUpdateFailure.None;

    public UserProfileUpdateFailure Failure { get; }

    public Dictionary<string, string[]> Errors { get; }

    public static UserProfileUpdateResult Success() =>
        new(UserProfileUpdateFailure.None);

    public static UserProfileUpdateResult Failed(
        UserProfileUpdateFailure failure,
        Dictionary<string, string[]>? errors = null)
    {
        if (failure == UserProfileUpdateFailure.None)
            throw new ArgumentException("A failure reason is required.", nameof(failure));

        return new UserProfileUpdateResult(failure, errors);
    }
}
