using Microsoft.EntityFrameworkCore;
using Mundialito.Application.Abstractions.Data;
using Mundialito.Domain.Matches;
using Mundialito.Domain.Players;
using Mundialito.Domain.Teams;

namespace Mundialito.Infrastructure.Persistence.Repositories;

internal sealed class TeamRepository(MundialitoDbContext db) : ITeamRepository
{
    public Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Teams.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<bool> NameExistsAsync(string name, Guid? excludeTeamId, CancellationToken cancellationToken) =>
        db.Teams.AnyAsync(t => t.Name == name && (excludeTeamId == null || t.Id != excludeTeamId), cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Teams.AnyAsync(t => t.Id == id, cancellationToken);

    public Task<bool> HasMatchesAsync(Guid id, CancellationToken cancellationToken) =>
        db.Matches.AnyAsync(m => m.HomeTeamId == id || m.AwayTeamId == id, cancellationToken);

    public void Add(Team team) => db.Teams.Add(team);
    public void Remove(Team team) => db.Teams.Remove(team);
}

internal sealed class PlayerRepository(MundialitoDbContext db) : IPlayerRepository
{
    public Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Players.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<bool> ShirtNumberTakenAsync(Guid teamId, int shirtNumber, Guid? excludePlayerId, CancellationToken cancellationToken) =>
        db.Players.AnyAsync(p => p.TeamId == teamId && p.ShirtNumber == shirtNumber &&
                                 (excludePlayerId == null || p.Id != excludePlayerId), cancellationToken);

    public Task<bool> HasGoalsAsync(Guid id, CancellationToken cancellationToken) =>
        db.Goals.AnyAsync(g => g.PlayerId == id, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Guid>> GetTeamIdsAsync(IReadOnlyCollection<Guid> playerIds, CancellationToken cancellationToken)
    {
        if (playerIds.Count == 0)
            return new Dictionary<Guid, Guid>();

        return await db.Players.AsNoTracking()
            .Where(p => playerIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.TeamId, cancellationToken);
    }

    public void Add(Player player) => db.Players.Add(player);
    public void Remove(Player player) => db.Players.Remove(player);
}

internal sealed class MatchRepository(MundialitoDbContext db) : IMatchRepository
{
    public Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Matches.Include(m => m.Goals).FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<bool> TeamHasMatchAtAsync(Guid homeTeamId, Guid awayTeamId, DateTime scheduledAtUtc, Guid? excludeMatchId, CancellationToken cancellationToken) =>
        db.Matches.AnyAsync(m =>
            m.ScheduledAtUtc == scheduledAtUtc &&
            (excludeMatchId == null || m.Id != excludeMatchId) &&
            (m.HomeTeamId == homeTeamId || m.AwayTeamId == homeTeamId ||
             m.HomeTeamId == awayTeamId || m.AwayTeamId == awayTeamId), cancellationToken);

    public void Add(Match match) => db.Matches.Add(match);
    public void Remove(Match match) => db.Matches.Remove(match);
}
