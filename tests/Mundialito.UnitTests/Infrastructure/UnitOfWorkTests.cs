using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Mundialito.Application.Abstractions.Events;
using Mundialito.Domain.Common;
using Mundialito.Domain.Players;
using Mundialito.Domain.Teams;
using Mundialito.Infrastructure.Persistence;
using Mundialito.Infrastructure.Persistence.Repositories;

namespace Mundialito.UnitTests.Infrastructure;

/// <summary>
/// Uses an in-memory SQLite database, which supports real transactions and unique constraints.
/// </summary>
public sealed class UnitOfWorkTests : IDisposable
{
    private sealed class RecordingPublisher : IDomainEventPublisher
    {
        public List<IDomainEvent> Published { get; } = [];

        public Task PublishAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
        {
            Published.AddRange(domainEvents);
            return Task.CompletedTask;
        }
    }

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly RecordingPublisher _publisher = new();

    public UnitOfWorkTests()
    {
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public void Dispose() => _connection.Dispose();

    private MundialitoDbContext NewContext() =>
        new(new DbContextOptionsBuilder<MundialitoDbContext>().UseSqlite(_connection).Options);

    private UnitOfWork NewUnitOfWork(MundialitoDbContext db) =>
        new(db, _publisher, NullLogger<UnitOfWork>.Instance);

    private static Team NewTeam(string name = "Alpha") => Team.Create(name, "City", DateTime.UtcNow).Value;

    [Fact]
    public async Task Nothing_is_persisted_until_commit_is_called()
    {
        await using (var db = NewContext())
        {
            new TeamRepository(db).Add(NewTeam());
            // No commit.
        }

        await using var check = NewContext();
        Assert.Equal(0, await check.Teams.CountAsync());
    }

    [Fact]
    public async Task Commit_persists_changes_from_multiple_repositories_in_one_transaction()
    {
        var team = NewTeam();
        await using (var db = NewContext())
        {
            new TeamRepository(db).Add(team);
            new PlayerRepository(db).Add(Player.Create(team.Id, "Ana", "Diaz", 9, PlayerPosition.Forward).Value);

            var result = await NewUnitOfWork(db).CommitAsync();

            Assert.True(result.IsSuccess);
        }

        await using var check = NewContext();
        Assert.Equal(1, await check.Teams.CountAsync());
        Assert.Equal(1, await check.Players.CountAsync());
    }

    [Fact]
    public async Task Commit_stores_and_publishes_domain_events_once()
    {
        await using var db = NewContext();
        var team = NewTeam();
        new TeamRepository(db).Add(team);

        await NewUnitOfWork(db).CommitAsync();

        var published = Assert.Single(_publisher.Published);
        Assert.IsType<TeamCreatedDomainEvent>(published);
        Assert.Empty(team.DomainEvents);
        Assert.Equal(1, await db.DomainEventLogs.CountAsync(e => e.EventType == nameof(TeamCreatedDomainEvent)));
    }

    [Fact]
    public async Task Failed_commit_rolls_back_everything_and_publishes_nothing()
    {
        await using (var db = NewContext())
        {
            new TeamRepository(db).Add(NewTeam("Alpha"));
            await NewUnitOfWork(db).CommitAsync();
        }
        _publisher.Published.Clear();

        await using (var db = NewContext())
        {
            var repo = new TeamRepository(db);
            repo.Add(NewTeam("Bravo"));
            repo.Add(NewTeam("Alpha")); // violates the unique name index

            var result = await NewUnitOfWork(db).CommitAsync();

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
        }

        Assert.Empty(_publisher.Published);
        await using var check = NewContext();
        Assert.Equal(new[] { "Alpha" }, await check.Teams.Select(t => t.Name).ToListAsync());
    }
}
