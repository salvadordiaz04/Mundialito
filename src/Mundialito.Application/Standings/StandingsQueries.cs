using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;
using Mundialito.Domain.Standings;

namespace Mundialito.Application.Standings;

/// <summary>Tournament table ordered by points, goal difference and goals for.</summary>
public sealed record GetStandingsQuery(PageRequest Page) : IQuery<PagedResponse<StandingRow>>;

public sealed record TopScorerDto(int Rank, Guid PlayerId, string PlayerName, Guid TeamId, string TeamName, int Goals);

/// <summary>Top scorers. Filter: teamId. Sort: goals (default), playerName, teamName.</summary>
public sealed record GetTopScorersQuery(PageRequest Page, Guid? TeamId) : IQuery<PagedResponse<TopScorerDto>>;
