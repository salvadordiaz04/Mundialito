using Microsoft.EntityFrameworkCore;
using Mundialito.Domain.Matches;
using Mundialito.Domain.Players;
using Mundialito.Domain.Teams;

namespace Mundialito.Infrastructure.Persistence;

/// <summary>
/// EF Core context used ONLY by the write side (commands). Reads go through Dapper.
/// SaveChanges must only be called by <see cref="UnitOfWork"/>.
/// </summary>
public sealed class MundialitoDbContext(DbContextOptions<MundialitoDbContext> options) : DbContext(options)
{
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<DomainEventLog> DomainEventLogs => Set<DomainEventLog>();
    public DbSet<IdempotencyRecordEntity> IdempotencyRecords => Set<IdempotencyRecordEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MundialitoDbContext).Assembly);
}
