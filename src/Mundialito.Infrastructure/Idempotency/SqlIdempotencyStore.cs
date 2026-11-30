using Dapper;
using Microsoft.Data.SqlClient;
using Mundialito.Application.Abstractions.Idempotency;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Idempotency;

internal sealed class SqlIdempotencyStore(ISqlConnectionFactory connections) : IIdempotencyStore
{
    public async Task<IdempotencyRecord?> GetAsync(string key, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT [Key], RequestPath, RequestHash, StatusCode, ResponseBody, Location, CreatedAtUtc
            FROM IdempotencyRecords
            WHERE [Key] = @Key
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<IdempotencyRecord>(
            new CommandDefinition(sql, new { Key = key }, cancellationToken: cancellationToken));
    }

    public async Task<bool> TrySaveAsync(IdempotencyRecord record, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO IdempotencyRecords ([Key], RequestPath, RequestHash, StatusCode, ResponseBody, Location, CreatedAtUtc)
            VALUES (@Key, @RequestPath, @RequestHash, @StatusCode, @ResponseBody, @Location, @CreatedAtUtc)
            """;

        await using var connection = await connections.OpenConnectionAsync(cancellationToken);
        try
        {
            await connection.ExecuteAsync(new CommandDefinition(sql, record, cancellationToken: cancellationToken));
            return true;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
    }
}
