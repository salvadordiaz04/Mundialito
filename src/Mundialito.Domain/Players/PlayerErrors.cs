using Mundialito.Domain.Common;

namespace Mundialito.Domain.Players;

public static class PlayerErrors
{
    public static readonly Error NameRequired = Error.Validation("Player.NameRequired", "First and last name are required.");
    public static readonly Error NameTooLong = Error.Validation("Player.NameTooLong", $"Names cannot exceed {Player.NameMaxLength} characters.");
    public static readonly Error InvalidShirtNumber = Error.Validation("Player.InvalidShirtNumber", "Shirt number must be between 1 and 99.");
    public static readonly Error InvalidPosition = Error.Validation("Player.InvalidPosition", "Position is not valid.");
    public static readonly Error DuplicateShirtNumber = Error.Conflict("Player.DuplicateShirtNumber", "Another player on the team already uses that shirt number.");
    public static readonly Error HasGoals = Error.Conflict("Player.HasGoals", "The player cannot be deleted because they have registered goals.");

    public static Error NotFound(Guid id) => Error.NotFound("Player.NotFound", $"Player '{id}' was not found.");
}
