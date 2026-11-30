namespace Mundialito.Application.Abstractions.Idempotency;

/// <summary>A stored response for a given Idempotency-Key.</summary>
public sealed record IdempotencyRecord(
    string Key,
    string RequestPath,
    string RequestHash,
    int StatusCode,
    string? ResponseBody,
    string? Location,
    DateTime CreatedAtUtc);

public interface IIdempotencyStore
{
    Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken);

    /// <summary>Returns false if a record with the same key already exists.</summary>
    Task<bool> TrySaveAsync(IdempotencyRecord record, CancellationToken cancellationToken);
}

/// <summary>The response produced by the original request.</summary>
public sealed record IdempotentResponse(int StatusCode, string? Body, string? Location);
