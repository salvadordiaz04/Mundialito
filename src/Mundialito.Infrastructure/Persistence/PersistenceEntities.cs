namespace Mundialito.Infrastructure.Persistence;

/// <summary>Every domain event is persisted in the same transaction as the change that raised it.</summary>
public sealed class DomainEventLog
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTime OccurredOnUtc { get; set; }
    public string? TraceId { get; set; }
}

/// <summary>Table mapping for stored idempotent responses (schema only; read/written with Dapper).</summary>
public sealed class IdempotencyRecordEntity
{
    public string Key { get; set; } = string.Empty;
    public string RequestPath { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public string? ResponseBody { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
