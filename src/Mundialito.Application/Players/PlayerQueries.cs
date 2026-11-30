using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;

namespace Mundialito.Application.Players;

public sealed record PlayerDto(
    Guid Id,
    Guid TeamId,
    string TeamName,
    string FirstName,
    string LastName,
    int ShirtNumber,
    string Position,
    int Goals);

/// <summary>Filters: teamId, name (first or last, contains), position. Sort: lastName, firstName, shirtNumber, position, goals, teamName.</summary>
public sealed record GetPlayersQuery(PageRequest Page, Guid? TeamId, string? Name, string? Position) : IQuery<PagedResponse<PlayerDto>>;

public sealed record GetPlayerByIdQuery(Guid PlayerId) : IQuery<PlayerDto>;
