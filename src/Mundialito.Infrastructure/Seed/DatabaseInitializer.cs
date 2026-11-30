using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mundialito.Application.Abstractions.Data;
using Mundialito.Application.Abstractions.Time;
using Mundialito.Domain.Matches;
using Mundialito.Domain.Players;
using Mundialito.Domain.Teams;
using Mundialito.Infrastructure.Persistence;

namespace Mundialito.Infrastructure.Seed;

public static class DatabaseInitializer
{
    /// <summary>
    /// Creates the database if needed (retrying while SQL Server starts in Docker)
    /// and seeds sample data when it is empty.
    /// </summary>
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));
        var db = provider.GetRequiredService<MundialitoDbContext>();

        const int maxAttempts = 10;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.EnsureCreatedAsync(cancellationToken);
                break;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning("Database not ready (attempt {Attempt}/{MaxAttempts}): {Reason}", attempt, maxAttempts, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
        }

        // Read side: create or update the stored procedures on every startup.
        await StoredProcedureDeployer.DeployAsync(db, logger, cancellationToken);

        if (await db.Teams.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Database already contains data; seed skipped");
            return;
        }

        // The seed runs outside any HTTP request; give it its own trace so its domain events are traceable too.
        using var activity = new System.Diagnostics.Activity("Mundialito.Seed").Start();
        logger.LogInformation("Seeding database (TraceId {TraceId})", activity.TraceId);
        await SeedAsync(provider, logger, cancellationToken);
    }

    private static async Task SeedAsync(IServiceProvider provider, ILogger logger, CancellationToken cancellationToken)
    {
        var teams = provider.GetRequiredService<ITeamRepository>();
        var players = provider.GetRequiredService<IPlayerRepository>();
        var matches = provider.GetRequiredService<IMatchRepository>();
        var unitOfWork = provider.GetRequiredService<IUnitOfWork>();
        var now = provider.GetRequiredService<IDateTimeProvider>().UtcNow;

        // 4 teams x 5 players.
        var squads = new (string Team, string City, (string First, string Last, int Number, PlayerPosition Position)[] Players)[]
        {
            ("Halcones FC", "San Salvador",
            [
                ("Carlos", "Mena", 1, PlayerPosition.Goalkeeper), ("Luis", "Ayala", 4, PlayerPosition.Defender),
                ("Mario", "Rivas", 8, PlayerPosition.Midfielder), ("Jorge", "Pineda", 10, PlayerPosition.Midfielder),
                ("Diego", "Flores", 9, PlayerPosition.Forward)
            ]),
            ("Tigres Unidos", "Santa Ana",
            [
                ("Andres", "Molina", 1, PlayerPosition.Goalkeeper), ("Kevin", "Castro", 3, PlayerPosition.Defender),
                ("Oscar", "Lemus", 6, PlayerPosition.Midfielder), ("Ricardo", "Henriquez", 11, PlayerPosition.Forward),
                ("Fernando", "Orellana", 9, PlayerPosition.Forward)
            ]),
            ("Atletico Volcan", "San Miguel",
            [
                ("Pablo", "Guevara", 12, PlayerPosition.Goalkeeper), ("Javier", "Portillo", 2, PlayerPosition.Defender),
                ("Ernesto", "Saravia", 5, PlayerPosition.Defender), ("Hugo", "Lopez", 7, PlayerPosition.Midfielder),
                ("Raul", "Zelaya", 9, PlayerPosition.Forward)
            ]),
            ("Deportivo Lago", "Santa Tecla",
            [
                ("Victor", "Alvarado", 1, PlayerPosition.Goalkeeper), ("Samuel", "Cruz", 5, PlayerPosition.Defender),
                ("Daniel", "Mejia", 8, PlayerPosition.Midfielder), ("Eduardo", "Ramos", 10, PlayerPosition.Midfielder),
                ("Nelson", "Arevalo", 19, PlayerPosition.Forward)
            ])
        };

        var teamEntities = new List<Team>();
        var playerEntities = new List<List<Player>>();
        foreach (var squad in squads)
        {
            var team = Team.Create(squad.Team, squad.City, now).Value;
            teams.Add(team);
            teamEntities.Add(team);

            var roster = squad.Players
                .Select(p => Player.Create(team.Id, p.First, p.Last, p.Number, p.Position).Value)
                .ToList();
            roster.ForEach(players.Add);
            playerEntities.Add(roster);
        }

        // 6 matches: a full round robin between the 4 teams.
        var pairs = new[] { (0, 1), (2, 3), (0, 2), (1, 3), (0, 3), (1, 2) };
        var firstDate = now.Date.AddDays(-14).AddHours(18);
        var matchEntities = pairs
            .Select((pair, i) => Match.Schedule(
                teamEntities[pair.Item1].Id, teamEntities[pair.Item2].Id, firstDate.AddDays(i * 5), "Estadio Corporativo").Value)
            .ToList();

        // 3 of them already played.
        Register(matchEntities[0], 0, 1, [(0, 4, 12), (0, 3, 55), (1, 3, 70)]);  // Halcones 2-1 Tigres
        Register(matchEntities[1], 2, 3, [(2, 4, 30), (3, 4, 88)]);              // Volcan 1-1 Lago
        Register(matchEntities[2], 0, 2, [(2, 4, 20), (2, 3, 41), (2, 4, 77)]);  // Halcones 0-3 Volcan

        matchEntities.ForEach(matches.Add);

        var result = await unitOfWork.CommitAsync(cancellationToken);
        if (result.IsFailure)
        {
            logger.LogError("Seed failed: {ErrorCode} {ErrorMessage}", result.ErrorCode, result.ErrorMessage);
            return;
        }

        logger.LogInformation("Seed completed: {Teams} teams, {Players} players, {Matches} matches",
            teamEntities.Count, playerEntities.Sum(r => r.Count), matchEntities.Count);

        void Register(Match match, int home, int away, (int TeamIndex, int PlayerIndex, int Minute)[] goals)
        {
            var entries = goals
                .Select(g => new GoalEntry(playerEntities[g.TeamIndex][g.PlayerIndex].Id, teamEntities[g.TeamIndex].Id, g.Minute))
                .ToList();
            var homeGoals = goals.Count(g => g.TeamIndex == home);
            var awayGoals = goals.Count(g => g.TeamIndex == away);
            match.RegisterResult(homeGoals, awayGoals, entries);
        }
    }
}
