using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Mundialito.Infrastructure.Persistence;

/// <summary>
/// Deploys the read-side stored procedures embedded in this assembly (Persistence/StoredProcedures/*.sql).
/// Every script is a single CREATE OR ALTER PROCEDURE batch, so running them on each startup is safe
/// and keeps the database in sync with the code.
/// </summary>
internal static class StoredProcedureDeployer
{
    public static async Task DeployAsync(MundialitoDbContext db, ILogger logger, CancellationToken cancellationToken)
    {
        var assembly = typeof(StoredProcedureDeployer).Assembly;
        var scripts = assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        foreach (var resource in scripts)
        {
            await using var stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync(cancellationToken);
            await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }

        logger.LogInformation("Deployed {Count} stored procedures", scripts.Count);
    }
}
