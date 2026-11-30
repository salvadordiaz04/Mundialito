using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;

namespace Mundialito.Application.Matches;

public sealed record MatchDto(
    Guid Id,
    Guid HomeTeamId,
    string HomeTeamName,
    Guid AwayTeamId,
    string AwayTeamName,
    DateTime ScheduledAtUtc,
    string? Venue,
    string Status,
    int? HomeGoals,
    int? AwayGoals);

public sealed record MatchGoalDto(Guid PlayerId, string PlayerName, Guid TeamId, string TeamName, int Minute);

public sealed record MatchDetailsDto(MatchDto Match, IReadOnlyList<MatchGoalDto> Goals);

/// <summary>Filters: dateFrom, dateTo, teamId (home or away), status. Sort: scheduledAt, status, homeTeam, awayTeam.</summary>
public sealed record GetMatchesQuery(PageRequest Page, DateTime? DateFrom, DateTime? DateTo, Guid? TeamId, string? Status)
    : IQuery<PagedResponse<MatchDto>>;

public sealed record GetMatchByIdQuery(Guid MatchId) : IQuery<MatchDetailsDto>;
