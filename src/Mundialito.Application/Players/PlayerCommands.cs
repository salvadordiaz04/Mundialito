using Mundialito.Application.Abstractions.Data;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Domain.Common;
using Mundialito.Domain.Players;
using Mundialito.Domain.Teams;

namespace Mundialito.Application.Players;

public sealed record CreatePlayerCommand(Guid TeamId, string FirstName, string LastName, int ShirtNumber, PlayerPosition Position) : ICommand<Guid>;

public sealed record UpdatePlayerCommand(Guid PlayerId, string FirstName, string LastName, int ShirtNumber, PlayerPosition Position) : ICommand;

public sealed record PatchPlayerCommand(Guid PlayerId, string? FirstName, string? LastName, int? ShirtNumber, PlayerPosition? Position) : ICommand;

public sealed record DeletePlayerCommand(Guid PlayerId) : ICommand;

internal sealed class CreatePlayerCommandHandler(ITeamRepository teams, IPlayerRepository players, IUnitOfWork unitOfWork)
    : ICommandHandler<CreatePlayerCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePlayerCommand command, CancellationToken cancellationToken)
    {
        if (!await teams.ExistsAsync(command.TeamId, cancellationToken))
            return TeamErrors.NotFound(command.TeamId);

        var created = Player.Create(command.TeamId, command.FirstName, command.LastName, command.ShirtNumber, command.Position);
        if (created.IsFailure)
            return created.Error;

        if (await players.ShirtNumberTakenAsync(command.TeamId, command.ShirtNumber, null, cancellationToken))
            return PlayerErrors.DuplicateShirtNumber;

        players.Add(created.Value);

        var commit = await unitOfWork.CommitAsync(cancellationToken);
        return commit.IsSuccess ? created.Value.Id : commit.Error;
    }
}

internal sealed class UpdatePlayerCommandHandler(IPlayerRepository players, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdatePlayerCommand>
{
    public async Task<Result> Handle(UpdatePlayerCommand command, CancellationToken cancellationToken)
    {
        var player = await players.GetByIdAsync(command.PlayerId, cancellationToken);
        if (player is null)
            return Result.Failure(PlayerErrors.NotFound(command.PlayerId));

        return await PlayerUpdate.ApplyAsync(player, command.FirstName, command.LastName, command.ShirtNumber, command.Position,
            players, unitOfWork, cancellationToken);
    }
}

internal sealed class PatchPlayerCommandHandler(IPlayerRepository players, IUnitOfWork unitOfWork)
    : ICommandHandler<PatchPlayerCommand>
{
    public async Task<Result> Handle(PatchPlayerCommand command, CancellationToken cancellationToken)
    {
        var player = await players.GetByIdAsync(command.PlayerId, cancellationToken);
        if (player is null)
            return Result.Failure(PlayerErrors.NotFound(command.PlayerId));

        return await PlayerUpdate.ApplyAsync(
            player,
            command.FirstName ?? player.FirstName,
            command.LastName ?? player.LastName,
            command.ShirtNumber ?? player.ShirtNumber,
            command.Position ?? player.Position,
            players, unitOfWork, cancellationToken);
    }
}

internal static class PlayerUpdate
{
    public static async Task<Result> ApplyAsync(
        Player player, string firstName, string lastName, int shirtNumber, PlayerPosition position,
        IPlayerRepository players, IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var updated = player.Update(firstName, lastName, shirtNumber, position);
        if (updated.IsFailure)
            return updated;

        if (await players.ShirtNumberTakenAsync(player.TeamId, shirtNumber, player.Id, cancellationToken))
            return Result.Failure(PlayerErrors.DuplicateShirtNumber);

        return await unitOfWork.CommitAsync(cancellationToken);
    }
}

/// <summary>Idempotent: deleting a player that no longer exists is still a success.</summary>
internal sealed class DeletePlayerCommandHandler(IPlayerRepository players, IUnitOfWork unitOfWork)
    : ICommandHandler<DeletePlayerCommand>
{
    public async Task<Result> Handle(DeletePlayerCommand command, CancellationToken cancellationToken)
    {
        var player = await players.GetByIdAsync(command.PlayerId, cancellationToken);
        if (player is null)
            return Result.Success();

        if (await players.HasGoalsAsync(player.Id, cancellationToken))
            return Result.Failure(PlayerErrors.HasGoals);

        players.Remove(player);
        return await unitOfWork.CommitAsync(cancellationToken);
    }
}
