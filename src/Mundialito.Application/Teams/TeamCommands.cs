using Mundialito.Application.Abstractions.Data;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Abstractions.Time;
using Mundialito.Domain.Common;
using Mundialito.Domain.Teams;

namespace Mundialito.Application.Teams;

public sealed record CreateTeamCommand(string Name, string? City) : ICommand<Guid>;

/// <summary>PUT: full replacement.</summary>
public sealed record UpdateTeamCommand(Guid TeamId, string Name, string? City) : ICommand;

/// <summary>PATCH: only the supplied fields change. An empty City clears it.</summary>
public sealed record PatchTeamCommand(Guid TeamId, string? Name, string? City) : ICommand;

public sealed record DeleteTeamCommand(Guid TeamId) : ICommand;

internal sealed class CreateTeamCommandHandler(ITeamRepository teams, IUnitOfWork unitOfWork, IDateTimeProvider clock)
    : ICommandHandler<CreateTeamCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTeamCommand command, CancellationToken cancellationToken)
    {
        var created = Team.Create(command.Name, command.City, clock.UtcNow);
        if (created.IsFailure)
            return created.Error;

        if (await teams.NameExistsAsync(created.Value.Name, null, cancellationToken))
            return TeamErrors.DuplicateName;

        teams.Add(created.Value);

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? created.Value.Id : commit.Error;
    }
}

internal sealed class UpdateTeamCommandHandler(ITeamRepository teams, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateTeamCommand>
{
    public async Task<Result> Handle(UpdateTeamCommand command, CancellationToken cancellationToken)
    {
        var team = await teams.GetByIdAsync(command.TeamId, cancellationToken);
        if (team is null)
            return Result.Failure(TeamErrors.NotFound(command.TeamId));

        var updated = team.Update(command.Name, command.City);
        if (updated.IsFailure)
            return updated;

        if (await teams.NameExistsAsync(team.Name, team.Id, cancellationToken))
            return Result.Failure(TeamErrors.DuplicateName);

        return await unitOfWork.CommitAsync(cancellationToken);
    }
}

internal sealed class PatchTeamCommandHandler(ITeamRepository teams, IUnitOfWork unitOfWork)
    : ICommandHandler<PatchTeamCommand>
{
    public async Task<Result> Handle(PatchTeamCommand command, CancellationToken cancellationToken)
    {
        var team = await teams.GetByIdAsync(command.TeamId, cancellationToken);
        if (team is null)
            return Result.Failure(TeamErrors.NotFound(command.TeamId));

        var updated = team.Update(command.Name ?? team.Name, command.City ?? team.City);
        if (updated.IsFailure)
            return updated;

        if (command.Name is not null && await teams.NameExistsAsync(team.Name, team.Id, cancellationToken))
            return Result.Failure(TeamErrors.DuplicateName);

        return await unitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>Idempotent: deleting a team that no longer exists is still a success.</summary>
internal sealed class DeleteTeamCommandHandler(ITeamRepository teams, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteTeamCommand>
{
    public async Task<Result> Handle(DeleteTeamCommand command, CancellationToken cancellationToken)
    {
        var team = await teams.GetByIdAsync(command.TeamId, cancellationToken);
        if (team is null)
            return Result.Success();

        if (await teams.HasMatchesAsync(team.Id, cancellationToken))
            return Result.Failure(TeamErrors.HasMatches);

        teams.Remove(team);
        return await unitOfWork.CommitAsync(cancellationToken);
    }
}
