namespace Ecommerce.Application.Common;

public enum FailureKind { Invalid, NotFound, Conflict, Unexpected }

/// <summary>DetailKeys: optional message keys for each reason, returned as errors[] (field null).</summary>
public sealed record Failure(FailureKind Kind, string Code, string MessageKey,
    IReadOnlyList<string>? DetailKeys = null);

public sealed record Outcome<T>(T? Value, Failure? Error)
{
    public static Outcome<T> Success(T value) => new(value, null);
    public static Outcome<T> Fail(FailureKind kind, string code, string messageKey) =>
        new(default, new Failure(kind, code, messageKey));
}

public sealed class DuplicateValueException : Exception;

/// <summary>
/// Optimistic concurrency: the row changed after it was read (another request saved first). The API answers
/// 409 concurrent_update and the client reloads and retries.
/// </summary>
public sealed class ConcurrencyConflictException : Exception;

public interface IApplicationTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
