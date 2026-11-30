using Mundialito.Domain.Common;

namespace Mundialito.Application.Abstractions.Data;

/// <summary>
/// Centralizes transactions for the write side. Repositories only stage changes;
/// nothing is persisted until <see cref="CommitAsync"/> is called explicitly.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Persists all staged changes from every repository in a single database transaction,
    /// stores the raised domain events, and publishes them after the transaction commits.
    /// </summary>
    Task<Result> CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>Discards all staged changes.</summary>
    void Rollback();
}
