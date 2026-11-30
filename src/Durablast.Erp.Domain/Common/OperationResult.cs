namespace Durablast.Erp.Domain.Common;

/// <summary>
/// Outcome of an expected operation (item not found, printer missing, location full).
/// Expected outcomes are results; exceptions are for real failures.
/// <see cref="Message"/> is one plain sentence a user can act on.
/// </summary>
public sealed record OperationResult(bool Succeeded, string Message)
{
    public static OperationResult Success(string message) => new(true, message);

    public static OperationResult Failure(string message) => new(false, message);
}
