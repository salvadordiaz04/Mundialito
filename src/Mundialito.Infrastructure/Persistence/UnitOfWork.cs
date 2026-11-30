using System.Diagnostics;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Mundialito.Application.Abstractions.Data;
using Mundialito.Application.Abstractions.Events;
using Mundialito.Domain.Common;

namespace Mundialito.Infrastructure.Persistence;

internal sealed class UnitOfWork(
    MundialitoDbContext dbContext,
    IDomainEventPublisher publisher,
    ILogger<UnitOfWork> logger) : IUnitOfWork
{
    public static readonly Error ConcurrencyConflict = Error.Conflict("Database.Conflict", "The data was changed by another request. Try again.");
    public static readonly Error UniqueConflict = Error.Conflict("Database.Duplicate", "The operation would create a duplicate record.");

    public async Task<Result> CommitAsync(CancellationToken cancellationToken = default)
    {
        var entities = dbContext.ChangeTracker.Entries<Entity>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();
        var domainEvents = entities.SelectMany(e => e.DomainEvents).ToList();

        // Persist the events in the same transaction as the state change (traceability).
        var traceId = Activity.Current?.TraceId.ToString();
        foreach (var domainEvent in domainEvents)
        {
            dbContext.DomainEventLogs.Add(new DomainEventLog
            {
                Id = domainEvent.EventId,
                EventType = domainEvent.GetType().Name,
                Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                OccurredOnUtc = domainEvent.OccurredOnUtc,
                TraceId = traceId
            });
        }

        var startedAt = Stopwatch.GetTimestamp();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var affected = await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogDebug("Unit of work committed {AffectedRows} rows and {EventCount} domain events in {ElapsedMs} ms",
                affected, domainEvents.Count, Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogWarning(ex, "Concurrency conflict while committing the unit of work");
            Rollback();
            return Result.Failure(ConcurrencyConflict);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogWarning("Unique constraint violation while committing the unit of work");
            Rollback();
            return Result.Failure(UniqueConflict);
        }

        // Events are published only after the transaction has committed.
        entities.ForEach(e => e.ClearDomainEvents());
        await publisher.PublishAsync(domainEvents, cancellationToken);

        return Result.Success();
    }

    public void Rollback() => dbContext.ChangeTracker.Clear();

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: 2601 or 2627 } ||
        (ex.InnerException?.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) ?? false);
}
