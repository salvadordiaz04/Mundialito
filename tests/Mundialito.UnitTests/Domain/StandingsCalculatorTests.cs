using Mundialito.Domain.Standings;

namespace Mundialito.UnitTests.Domain;

public class StandingsCalculatorTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();
    private static readonly Guid D = Guid.NewGuid();

    private static readonly Dictionary<Guid, string> Teams = new()
    {
        [A] = "Alpha", [B] = "Bravo", [C] = "Charlie", [D] = "Delta"
    };

    [Theory]
    [InlineData(1, 0, 0, 3)]
    [InlineData(0, 1, 0, 1)]
    [InlineData(0, 0, 1, 0)]
    [InlineData(2, 1, 3, 7)]
    public void CalculatePoints_awards_3_for_win_1_for_draw_0_for_loss(int won, int drawn, int lost, int expected)
    {
        Assert.Equal(expected, TournamentRules.CalculatePoints(won, drawn, lost));
    }

    [Fact]
    public void FromMatches_counts_played_won_drawn_lost_and_goals_for_both_teams()
    {
        var records = StandingsCalculator.FromMatches(Teams, [(A, B, 2, 1), (C, A, 0, 0)]);

        var a = records.Single(r => r.TeamId == A);
        Assert.Equal((2, 1, 1, 0, 2, 1), (a.Played, a.Won, a.Drawn, a.Lost, a.GoalsFor, a.GoalsAgainst));

        var b = records.Single(r => r.TeamId == B);
        Assert.Equal((1, 0, 0, 1, 1, 2), (b.Played, b.Won, b.Drawn, b.Lost, b.GoalsFor, b.GoalsAgainst));

        var d = records.Single(r => r.TeamId == D);
        Assert.Equal(0, d.Played);
    }

    [Fact]
    public void Goal_difference_is_goals_for_minus_goals_against()
    {
        var table = StandingsCalculator.Build([new TeamRecord(A, "Alpha", 3, 1, 1, 1, 4, 7)]);

        Assert.Equal(-3, table[0].GoalDifference);
    }

    [Fact]
    public void Table_is_ordered_by_points_first()
    {
        var table = StandingsCalculator.Build(
        [
            new TeamRecord(A, "Alpha", 2, 0, 2, 0, 10, 0),  // 2 pts, big goal difference
            new TeamRecord(B, "Bravo", 2, 1, 0, 1, 1, 1)    // 3 pts
        ]);

        Assert.Equal(new[] { B, A }, table.Select(r => r.TeamId));
        Assert.Equal(new[] { 1, 2 }, table.Select(r => r.Position));
    }

    [Fact]
    public void Ties_on_points_are_broken_by_goal_difference()
    {
        var table = StandingsCalculator.Build(
        [
            new TeamRecord(A, "Alpha", 1, 1, 0, 0, 1, 0),  // 3 pts, GD +1
            new TeamRecord(B, "Bravo", 1, 1, 0, 0, 3, 0)   // 3 pts, GD +3
        ]);

        Assert.Equal(new[] { B, A }, table.Select(r => r.TeamId));
    }

    [Fact]
    public void Ties_on_points_and_goal_difference_are_broken_by_goals_for()
    {
        var table = StandingsCalculator.Build(
        [
            new TeamRecord(A, "Alpha", 1, 0, 1, 0, 1, 1),  // 1 pt, GD 0, GF 1
            new TeamRecord(B, "Bravo", 1, 0, 1, 0, 2, 2)   // 1 pt, GD 0, GF 2
        ]);

        Assert.Equal(new[] { B, A }, table.Select(r => r.TeamId));
    }

    [Fact]
    public void Full_round_from_matches_produces_expected_table()
    {
        // Same results as the seed data.
        var records = StandingsCalculator.FromMatches(Teams, [(A, B, 2, 1), (C, D, 1, 1), (A, C, 0, 3)]);

        var table = StandingsCalculator.Build(records);

        Assert.Equal(new[] { C, A, D, B }, table.Select(r => r.TeamId));
        Assert.Equal(new[] { 4, 3, 1, 0 }, table.Select(r => r.Points));
    }
}
