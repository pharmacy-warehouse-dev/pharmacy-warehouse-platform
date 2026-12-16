namespace Pharmacy_Warehouse_Application.Common;

public enum UserCreationFailure
{
    None,
    DuplicateEmail,
    DuplicatePhone,
    Validation
}

public sealed class UserCreationResult
{
    private UserCreationResult(
        UserCreationFailure failure,
        Dictionary<string, string[]>? errors = null)
    {
        Failure = failure;
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public bool Succeeded => Failure == UserCreationFailure.None;

    public UserCreationFailure Failure { get; }

    public Dictionary<string, string[]> Errors { get; }

    public static UserCreationResult Success() => new(UserCreationFailure.None);

    public static UserCreationResult Failed(
        UserCreationFailure failure,
        Dictionary<string, string[]>? errors = null)
    {
        if (failure == UserCreationFailure.None)
            throw new ArgumentException("A failure reason is required.", nameof(failure));

        return new UserCreationResult(failure, errors);
    }
}
