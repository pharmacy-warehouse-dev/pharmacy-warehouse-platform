using Pharmacy_Warehouse_Application.Enums;

namespace Pharmacy_Warehouse_Application.Common;

public sealed class UserCreationResult
{
    private UserCreationResult(
        IdentityUserOperationFailure failure,
        Dictionary<string, string[]>? errors = null)
    {
        Failure = failure;
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public bool Succeeded => Failure == IdentityUserOperationFailure.None;

    public IdentityUserOperationFailure Failure { get; }

    public Dictionary<string, string[]> Errors { get; }

    public static UserCreationResult Success() => new(IdentityUserOperationFailure.None);

    public static UserCreationResult Failed(
        IdentityUserOperationFailure failure,
        Dictionary<string, string[]>? errors = null)
    {
        if (failure == IdentityUserOperationFailure.None)
            throw new ArgumentException("A failure reason is required.", nameof(failure));

        return new UserCreationResult(failure, errors);
    }
}
