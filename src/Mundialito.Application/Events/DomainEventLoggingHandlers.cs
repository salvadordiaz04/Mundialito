using Microsoft.Extensions.Logging;
using Mundialito.Application.Abstractions.Events;
using Mundialito.Domain.Matches;
using Mundialito.Domain.Teams;

namespace Mundialito.Application.Events;

internal sealed class TeamCreatedDomainEventHandler(ILogger<TeamCreatedDomainEventHandler> logger)
    : IDomainEventHandler<TeamCreatedDomainEvent>
{
    public Task Handle(TeamCreatedDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Domain event {EventName} {EventId}: team {TeamId} ({TeamName}) was created",
            nameof(TeamCreatedDomainEvent), domainEvent.EventId, domainEvent.TeamId, domainEvent.TeamName);
        return Task.CompletedTask;
    }
}

internal sealed class MatchResultRegisteredDomainEventHandler(ILogger<MatchResultRegisteredDomainEventHandler> logger)
    : IDomainEventHandler<MatchResultRegisteredDomainEvent>
{
    public Task Handle(MatchResultRegisteredDomainEvent domainEvent, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Domain event {EventName} {EventId}: match {MatchId} finished {HomeGoals}-{AwayGoals} (home {HomeTeamId}, away {AwayTeamId})",
            nameof(MatchResultRegisteredDomainEvent), domainEvent.EventId, domainEvent.MatchId,
            domainEvent.HomeGoals, domainEvent.AwayGoals, domainEvent.HomeTeamId, domainEvent.AwayTeamId);
        return Task.CompletedTask;
    }
}
