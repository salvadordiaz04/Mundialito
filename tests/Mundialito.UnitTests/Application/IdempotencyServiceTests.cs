using Microsoft.Extensions.Logging.Abstractions;
using Mundialito.Application.Abstractions.Idempotency;
using Mundialito.Application.Abstractions.Time;

namespace Mundialito.UnitTests.Application;

public class IdempotencyServiceTests
{
    private sealed class InMemoryStore : IIdempotencyStore
    {
        public Dictionary<string, IdempotencyRecord> Records { get; } = [];

        public Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken) =>
            Task.FromResult(Records.GetValueOrDefault(key));

        public Task<bool> TrySaveAsync(IdempotencyRecord record, CancellationToken cancellationToken) =>
            Task.FromResult(Records.TryAdd(record.Key, record));
    }

    private sealed class FixedClock : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    }

    private readonly InMemoryStore _store = new();
    private readonly IdempotencyService _service;
    private int _executions;

    public IdempotencyServiceTests() =>
        _service = new IdempotencyService(_store, new FixedClock(), NullLogger<IdempotencyService>.Instance);

    private Task<IdempotentResponse> CreateTeam(int status = 201)
    {
        _executions++;
        return Task.FromResult(new IdempotentResponse(status, $"{{\"id\":\"{_executions}\"}}", $"/api/teams/{_executions}"));
    }

    [Fact]
    public async Task First_request_executes_and_stores_the_response()
    {
        var outcome = await _service.ExecuteAsync("key-1", "POST /api/teams", "hash-a", () => CreateTeam(), CancellationToken.None);

        Assert.Equal(IdempotencyOutcomeKind.Executed, outcome.Kind);
        Assert.Equal(1, _executions);
        Assert.True(_store.Records.ContainsKey("key-1"));
    }

    [Fact]
    public async Task Repeated_request_returns_the_original_response_without_executing_again()
    {
        var first = await _service.ExecuteAsync("key-1", "POST /api/teams", "hash-a", () => CreateTeam(), CancellationToken.None);
        var second = await _service.ExecuteAsync("key-1", "POST /api/teams", "hash-a", () => CreateTeam(), CancellationToken.None);

        Assert.Equal(1, _executions);
        Assert.Equal(IdempotencyOutcomeKind.Replayed, second.Kind);
        Assert.Equal(first.Response, second.Response);
    }

    [Fact]
    public async Task Same_key_with_a_different_payload_is_rejected()
    {
        await _service.ExecuteAsync("key-1", "POST /api/teams", "hash-a", () => CreateTeam(), CancellationToken.None);

        var outcome = await _service.ExecuteAsync("key-1", "POST /api/teams", "hash-b", () => CreateTeam(), CancellationToken.None);

        Assert.Equal(IdempotencyOutcomeKind.KeyReusedWithDifferentPayload, outcome.Kind);
        Assert.Equal(1, _executions);
    }

    [Fact]
    public async Task Failed_responses_are_not_stored_so_the_client_can_retry()
    {
        await _service.ExecuteAsync("key-1", "POST /api/teams", "hash-a", () => CreateTeam(status: 400), CancellationToken.None);
        var retry = await _service.ExecuteAsync("key-1", "POST /api/teams", "hash-a", () => CreateTeam(), CancellationToken.None);

        Assert.Equal(2, _executions);
        Assert.Equal(IdempotencyOutcomeKind.Executed, retry.Kind);
    }
}
