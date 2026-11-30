using Microsoft.Extensions.Logging;
using Mundialito.Application.Abstractions.Time;
using Mundialito.Domain.Common;

namespace Mundialito.Application.Abstractions.Idempotency;

public enum IdempotencyOutcomeKind
{
    Executed,
    Replayed,
    KeyReusedWithDifferentPayload
}

public sealed record IdempotencyOutcome(IdempotencyOutcomeKind Kind, IdempotentResponse? Response);

public static class IdempotencyErrors
{
    public const string HeaderName = "Idempotency-Key";
    public const int MaxKeyLength = 100;

    public static readonly Error MissingKey = Error.Validation("Idempotency.MissingKey", $"The '{HeaderName}' header is required for POST requests.");
    public static readonly Error InvalidKey = Error.Validation("Idempotency.InvalidKey", $"The '{HeaderName}' header must be between 1 and {MaxKeyLength} characters.");
    public static readonly Error KeyReused = Error.Conflict("Idempotency.KeyReused", "This Idempotency-Key was already used with a different request.");
}

/// <summary>
/// Executes a POST at most once per Idempotency-Key.
/// A repeated request with the same key and payload gets the original response back;
/// the same key with a different payload is a conflict.
/// Only successful (2xx) responses are stored, so a failed request can be retried with the same key.
/// </summary>
public sealed class IdempotencyService(
    IIdempotencyStore store,
    IDateTimeProvider clock,
    ILogger<IdempotencyService> logger)
{
    public async Task<IdempotencyOutcome> ExecuteAsync(
        string key,
        string requestPath,
        string requestHash,
        Func<Task<IdempotentResponse>> action,
        CancellationToken cancellationToken)
    {
        var existing = await store.GetAsync(key, cancellationToken);
        if (existing is not null)
            return FromExisting(existing, requestPath, requestHash);

        var response = await action();

        if (response.StatusCode is >= 200 and < 300)
        {
            var record = new IdempotencyRecord(key, requestPath, requestHash, response.StatusCode, response.Body, response.Location, clock.UtcNow);
            var saved = await store.TrySaveAsync(record, cancellationToken);
            if (!saved)
            {
                // A concurrent request with the same key won the race. Return its stored response.
                logger.LogWarning("Idempotency key {IdempotencyKey} was stored by a concurrent request", key);
                var winner = await store.GetAsync(key, cancellationToken);
                if (winner is not null)
                    return FromExisting(winner, requestPath, requestHash);
            }
        }

        return new IdempotencyOutcome(IdempotencyOutcomeKind.Executed, response);
    }

    private IdempotencyOutcome FromExisting(IdempotencyRecord existing, string requestPath, string requestHash)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal) ||
            !string.Equals(existing.RequestPath, requestPath, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Idempotency key {IdempotencyKey} reused with a different payload", existing.Key);
            return new IdempotencyOutcome(IdempotencyOutcomeKind.KeyReusedWithDifferentPayload, null);
        }

        logger.LogInformation("Replaying stored response for idempotency key {IdempotencyKey}", existing.Key);
        return new IdempotencyOutcome(
            IdempotencyOutcomeKind.Replayed,
            new IdempotentResponse(existing.StatusCode, existing.ResponseBody, existing.Location));
    }
}
