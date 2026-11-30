using Mundialito.Domain.Common;

namespace Mundialito.Domain.Teams;

public static class TeamErrors
{
    public static readonly Error NameRequired = Error.Validation("Team.NameRequired", "Team name is required.");
    public static readonly Error NameTooLong = Error.Validation("Team.NameTooLong", $"Team name cannot exceed {Team.NameMaxLength} characters.");
    public static readonly Error CityTooLong = Error.Validation("Team.CityTooLong", $"City cannot exceed {Team.CityMaxLength} characters.");
    public static readonly Error DuplicateName = Error.Conflict("Team.DuplicateName", "A team with the same name already exists.");
    public static readonly Error HasMatches = Error.Conflict("Team.HasMatches", "The team cannot be deleted because it has matches.");

    public static Error NotFound(Guid id) => Error.NotFound("Team.NotFound", $"Team '{id}' was not found.");
}
