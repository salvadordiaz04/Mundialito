using Mundialito.Domain.Common;

namespace Mundialito.Domain.Matches;

public sealed record MatchResultRegisteredDomainEvent(
    Guid MatchId,
    Guid HomeTeamId,
    Guid AwayTeamId,
    int HomeGoals,
    int AwayGoals) : DomainEvent;
