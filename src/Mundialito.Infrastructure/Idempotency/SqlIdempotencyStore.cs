using System.Data;
using Dapper;
using Mundialito.Application.Abstractions.Idempotency;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Idempotency;

internal sealed class SqlIdempotencyStore(ISqlConnectionFactory connections) : IIdempotencyStore
{
    public async Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<IdempotencyRecord>(new CommandDefinition(
            StoredProcedures.IdempotencyGet,
            new { Key = key },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }

    public async Task<bool> TrySaveAsync(IdempotencyRecord record, CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            StoredProcedures.IdempotencyInsert,
            record,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}
