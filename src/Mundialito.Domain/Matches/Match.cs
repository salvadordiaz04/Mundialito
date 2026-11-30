using Mundialito.Domain.Common;

namespace Mundialito.Domain.Matches;

public enum MatchStatus
{
    Scheduled = 0,
    Finished = 1
}

/// <summary>
/// A goal scored in the match, as supplied when registering the result.
/// </summary>
public sealed record GoalEntry(Guid PlayerId, Guid TeamId, int Minute);

public sealed class Match : Entity
{
    public const int VenueMaxLength = 100;

    private readonly List<Goal> _goals = [];

    private Match(Guid id, Guid homeTeamId, Guid awayTeamId, DateTime scheduledAtUtc, string? venue) : base(id)
    {
        HomeTeamId = homeTeamId;
        AwayTeamId = awayTeamId;
        ScheduledAtUtc = scheduledAtUtc;
        Venue = venue;
        Status = MatchStatus.Scheduled;
    }

    private Match() { }

    public Guid HomeTeamId { get; private set; }
    public Guid AwayTeamId { get; private set; }
    public DateTime ScheduledAtUtc { get; private set; }
    public string? Venue { get; private set; }
    public MatchStatus Status { get; private set; }
    public int? HomeGoals { get; private set; }
    public int? AwayGoals { get; private set; }
    public IReadOnlyCollection<Goal> Goals => _goals.AsReadOnly();

    public static Result<Match> Schedule(Guid homeTeamId, Guid awayTeamId, DateTime scheduledAtUtc, string? venue)
    {
        if (homeTeamId == awayTeamId)
            return MatchErrors.SameTeams;
        if (venue is not null && venue.Trim().Length > VenueMaxLength)
            return MatchErrors.VenueTooLong;

        return new Match(Guid.NewGuid(), homeTeamId, awayTeamId, scheduledAtUtc, Normalize(venue));
    }

    public Result Reschedule(DateTime scheduledAtUtc, string? venue)
    {
        if (Status == MatchStatus.Finished)
            return Result.Failure(MatchErrors.AlreadyFinished);
        if (venue is not null && venue.Trim().Length > VenueMaxLength)
            return Result.Failure(MatchErrors.VenueTooLong);

        ScheduledAtUtc = scheduledAtUtc;
        Venue = Normalize(venue);
        return Result.Success();
    }

    /// <summary>
    /// Registers the final score. Each goal must belong to one of the two teams,
    /// and the scorers must add up to the score.
    /// </summary>
    public Result RegisterResult(int homeGoals, int awayGoals, IReadOnlyCollection<GoalEntry> goals)
    {
        if (Status == MatchStatus.Finished)
            return Result.Failure(MatchErrors.AlreadyFinished);
        if (homeGoals < 0 || awayGoals < 0)
            return Result.Failure(MatchErrors.NegativeScore);
        if (goals.Any(g => g.TeamId != HomeTeamId && g.TeamId != AwayTeamId))
            return Result.Failure(MatchErrors.GoalTeamNotInMatch);
        if (goals.Any(g => g.Minute is < 1 or > 130))
            return Result.Failure(MatchErrors.InvalidMinute);
        if (goals.Count(g => g.TeamId == HomeTeamId) != homeGoals ||
            goals.Count(g => g.TeamId == AwayTeamId) != awayGoals)
            return Result.Failure(MatchErrors.ScorersDoNotMatchScore);

        HomeGoals = homeGoals;
        AwayGoals = awayGoals;
        Status = MatchStatus.Finished;
        _goals.AddRange(goals.Select(g => Goal.Create(Id, g.PlayerId, g.TeamId, g.Minute)));

        Raise(new MatchResultRegisteredDomainEvent(Id, HomeTeamId, AwayTeamId, homeGoals, awayGoals));
        return Result.Success();
    }

    public bool CanBeDeleted => Status == MatchStatus.Scheduled;

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
