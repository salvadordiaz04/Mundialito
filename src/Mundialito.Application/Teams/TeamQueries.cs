using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Common;

namespace Mundialito.Application.Teams;

public sealed record TeamDto(Guid Id, string Name, string? City, int PlayerCount, DateTime CreatedAtUtc);

/// <summary>Filters: name (contains), city (contains). Sort: name, city, createdAt, playerCount.</summary>
public sealed record GetTeamsQuery(PageRequest Page, string? Name, string? City) : IQuery<PagedResponse<TeamDto>>;

public sealed record GetTeamByIdQuery(Guid TeamId) : IQuery<TeamDto>;
