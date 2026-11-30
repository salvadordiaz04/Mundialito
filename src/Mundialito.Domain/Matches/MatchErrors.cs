using Mundialito.Domain.Common;

namespace Mundialito.Domain.Matches;

public static class MatchErrors
{
    public static readonly Error SameTeams = Error.Validation("Match.SameTeams", "A team cannot play against itself.");
    public static readonly Error VenueTooLong = Error.Validation("Match.VenueTooLong", $"Venue cannot exceed {Match.VenueMaxLength} characters.");
    public static readonly Error NegativeScore = Error.Validation("Match.NegativeScore", "Goals cannot be negative.");
    public static readonly Error InvalidMinute = Error.Validation("Match.InvalidMinute", "Goal minute must be between 1 and 130.");
    public static readonly Error GoalTeamNotInMatch = Error.Validation("Match.GoalTeamNotInMatch", "Every goal must belong to one of the two teams.");
    public static readonly Error ScorersDoNotMatchScore = Error.Validation("Match.ScorersDoNotMatchScore", "The number of scorers must match the score of each team.");
    public static readonly Error ScorerNotInTeam = Error.Validation("Match.ScorerNotInTeam", "Every scorer must be a player of the team the goal is credited to.");
    public static readonly Error AlreadyFinished = Error.Conflict("Match.AlreadyFinished", "The match already has a registered result.");
    public static readonly Error CannotDeleteFinished = Error.Conflict("Match.CannotDeleteFinished", "A finished match cannot be deleted.");
    public static readonly Error TeamAlreadyScheduled = Error.Conflict("Match.TeamAlreadyScheduled", "One of the teams already has a match at that date and time.");

    public static Error NotFound(Guid id) => Error.NotFound("Match.NotFound", $"Match '{id}' was not found.");
}
