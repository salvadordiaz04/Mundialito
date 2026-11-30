using Mundialito.Application.Abstractions.Data;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Domain.Common;
using Mundialito.Domain.Matches;
using Mundialito.Domain.Teams;

namespace Mundialito.Application.Matches;

public sealed record ScheduleMatchCommand(Guid HomeTeamId, Guid AwayTeamId, DateTime ScheduledAtUtc, string? Venue) : ICommand<Guid>;

/// <summary>PATCH: change date and/or venue of a scheduled match.</summary>
public sealed record RescheduleMatchCommand(Guid MatchId, DateTime? ScheduledAtUtc, string? Venue) : ICommand;

public sealed record GoalInput(Guid PlayerId, Guid TeamId, int Minute);

public sealed record RegisterMatchResultCommand(Guid MatchId, int HomeGoals, int AwayGoals, IReadOnlyCollection<GoalInput> Goals) : ICommand;

public sealed record DeleteMatchCommand(Guid MatchId) : ICommand;

internal sealed class ScheduleMatchCommandHandler(ITeamRepository teams, IMatchRepository matches, IUnitOfWork unitOfWork)
    : ICommandHandler<ScheduleMatchCommand, Guid>
{
    public async Task<Result<Guid>> Handle(ScheduleMatchCommand command, CancellationToken cancellationToken)
    {
        var scheduled = Match.Schedule(command.HomeTeamId, command.AwayTeamId, command.ScheduledAtUtc, command.Venue);
        if (scheduled.IsFailure)
            return scheduled.Error;

        if (!await teams.ExistsAsync(command.HomeTeamId, cancellationToken))
            return TeamErrors.NotFound(command.HomeTeamId);
        if (!await teams.ExistsAsync(command.AwayTeamId, cancellationToken))
            return TeamErrors.NotFound(command.AwayTeamId);

        if (await matches.TeamHasMatchAtAsync(command.HomeTeamId, command.AwayTeamId, command.ScheduledAtUtc, null, cancellationToken))
            return MatchErrors.TeamAlreadyScheduled;

        matches.Add(scheduled.Value);

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? scheduled.Value.Id : commit.Error;
    }
}

internal sealed class RescheduleMatchCommandHandler(IMatchRepository matches, IUnitOfWork unitOfWork)
    : ICommandHandler<RescheduleMatchCommand>
{
    public async Task<Result> Handle(RescheduleMatchCommand command, CancellationToken cancellationToken)
    {
        var match = await matches.GetByIdAsync(command.MatchId, cancellationToken);
        if (match is null)
            return Result.Failure(MatchErrors.NotFound(command.MatchId));

        var newDate = command.ScheduledAtUtc ?? match.ScheduledAtUtc;
        var rescheduled = match.Reschedule(newDate, command.Venue ?? match.Venue);
        if (rescheduled.IsFailure)
            return rescheduled;

        if (command.ScheduledAtUtc is not null &&
            await matches.TeamHasMatchAtAsync(match.HomeTeamId, match.AwayTeamId, newDate, match.Id, cancellationToken))
            return Result.Failure(MatchErrors.TeamAlreadyScheduled);

        return await unitOfWork.CommitAsync(cancellationToken);
    }
}

internal sealed class RegisterMatchResultCommandHandler(IMatchRepository matches, IPlayerRepository players, IUnitOfWork unitOfWork)
    : ICommandHandler<RegisterMatchResultCommand>
{
    public async Task<Result> Handle(RegisterMatchResultCommand command, CancellationToken cancellationToken)
    {
        var match = await matches.GetByIdAsync(command.MatchId, cancellationToken);
        if (match is null)
            return Result.Failure(MatchErrors.NotFound(command.MatchId));

        // Every scorer must exist and play for the team the goal is credited to.
        var playerIds = command.Goals.Select(g => g.PlayerId).Distinct().ToList();
        var playerTeams = await players.GetTeamIdsAsync(playerIds, cancellationToken);
        if (command.Goals.Any(g => !playerTeams.TryGetValue(g.PlayerId, out var teamId) || teamId != g.TeamId))
            return Result.Failure(MatchErrors.ScorerNotInTeam);

        var goals = command.Goals.Select(g => new GoalEntry(g.PlayerId, g.TeamId, g.Minute)).ToList();
        var registered = match.RegisterResult(command.HomeGoals, command.AwayGoals, goals);
        if (registered.IsFailure)
            return registered;

        return await unitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>Idempotent: deleting a match that no longer exists is still a success.</summary>
internal sealed class DeleteMatchCommandHandler(IMatchRepository matches, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteMatchCommand>
{
    public async Task<Result> Handle(DeleteMatchCommand command, CancellationToken cancellationToken)
    {
        var match = await matches.GetByIdAsync(command.MatchId, cancellationToken);
        if (match is null)
            return Result.Success();

        if (!match.CanBeDeleted)
            return Result.Failure(MatchErrors.CannotDeleteFinished);

        matches.Remove(match);
        return await unitOfWork.CommitAsync(cancellationToken);
    }
}
