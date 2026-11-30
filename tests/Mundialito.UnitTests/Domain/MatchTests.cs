using Mundialito.Domain.Matches;

namespace Mundialito.UnitTests.Domain;

public class MatchTests
{
    private static readonly Guid Home = Guid.NewGuid();
    private static readonly Guid Away = Guid.NewGuid();

    private static Match NewMatch() => Match.Schedule(Home, Away, DateTime.UtcNow, "Field 1").Value;

    [Fact]
    public void Team_cannot_play_itself()
    {
        var result = Match.Schedule(Home, Home, DateTime.UtcNow, null);

        Assert.Equal(MatchErrors.SameTeams, result.Error);
    }

    [Fact]
    public void Registering_a_result_finishes_the_match_and_raises_an_event()
    {
        var match = NewMatch();

        var result = match.RegisterResult(1, 0, [new GoalEntry(Guid.NewGuid(), Home, 10)]);

        Assert.True(result.IsSuccess);
        Assert.Equal(MatchStatus.Finished, match.Status);
        Assert.Single(match.Goals);
        var evt = Assert.IsType<MatchResultRegisteredDomainEvent>(Assert.Single(match.DomainEvents));
        Assert.Equal((1, 0), (evt.HomeGoals, evt.AwayGoals));
    }

    [Fact]
    public void Result_cannot_be_registered_twice()
    {
        var match = NewMatch();
        match.RegisterResult(0, 0, []);

        var second = match.RegisterResult(1, 0, [new GoalEntry(Guid.NewGuid(), Home, 10)]);

        Assert.Equal(MatchErrors.AlreadyFinished, second.Error);
    }

    [Fact]
    public void Scorers_must_add_up_to_the_score()
    {
        var match = NewMatch();

        var result = match.RegisterResult(2, 0, [new GoalEntry(Guid.NewGuid(), Home, 10)]);

        Assert.Equal(MatchErrors.ScorersDoNotMatchScore, result.Error);
        Assert.Equal(MatchStatus.Scheduled, match.Status);
    }

    [Fact]
    public void Goals_must_belong_to_one_of_the_teams()
    {
        var match = NewMatch();

        var result = match.RegisterResult(1, 0, [new GoalEntry(Guid.NewGuid(), Guid.NewGuid(), 10)]);

        Assert.Equal(MatchErrors.GoalTeamNotInMatch, result.Error);
    }
}
