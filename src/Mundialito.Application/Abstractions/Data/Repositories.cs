using Mundialito.Domain.Matches;
using Mundialito.Domain.Players;
using Mundialito.Domain.Teams;

namespace Mundialito.Application.Abstractions.Data;

// Write-side repositories (EF Core). They stage changes; IUnitOfWork commits them.

public interface ITeamRepository
{
    Task<Team?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, Guid? excludeTeamId, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> HasMatchesAsync(Guid id, CancellationToken cancellationToken);
    void Add(Team team);
    void Remove(Team team);
}

public interface IPlayerRepository
{
    Task<Player?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ShirtNumberTakenAsync(Guid teamId, int shirtNumber, Guid? excludePlayerId, CancellationToken cancellationToken);
    Task<bool> HasGoalsAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<Guid, Guid>> GetTeamIdsAsync(IReadOnlyCollection<Guid> playerIds, CancellationToken cancellationToken);
    void Add(Player player);
    void Remove(Player player);
}

public interface IMatchRepository
{
    Task<Match?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> TeamHasMatchAtAsync(Guid homeTeamId, Guid awayTeamId, DateTime scheduledAtUtc, Guid? excludeMatchId, CancellationToken cancellationToken);
    void Add(Match match);
    void Remove(Match match);
}
