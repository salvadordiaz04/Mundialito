namespace Mundialito.Domain.Standings;

/// <summary>Raw aggregated numbers for a team, as read from the database.</summary>
public sealed record TeamRecord(Guid TeamId, string TeamName, int Played, int Won, int Drawn, int Lost, int GoalsFor, int GoalsAgainst);

public sealed record StandingRow(
    int Position,
    Guid TeamId,
    string TeamName,
    int Played,
    int Won,
    int Drawn,
    int Lost,
    int GoalsFor,
    int GoalsAgainst,
    int GoalDifference,
    int Points);

/// <summary>
/// Builds the standings table. Order: points, goal difference, goals for (then name, for a stable order).
/// </summary>
public static class StandingsCalculator
{
    public static IReadOnlyList<StandingRow> Build(IEnumerable<TeamRecord> records) =>
        records
            .Select(r => new
            {
                Record = r,
                Points = TournamentRules.CalculatePoints(r.Won, r.Drawn, r.Lost),
                GoalDifference = r.GoalsFor - r.GoalsAgainst
            })
            .OrderByDescending(x => x.Points)
            .ThenByDescending(x => x.GoalDifference)
            .ThenByDescending(x => x.Record.GoalsFor)
            .ThenBy(x => x.Record.TeamName, StringComparer.OrdinalIgnoreCase)
            .Select((x, index) => new StandingRow(
                index + 1,
                x.Record.TeamId,
                x.Record.TeamName,
                x.Record.Played,
                x.Record.Won,
                x.Record.Drawn,
                x.Record.Lost,
                x.Record.GoalsFor,
                x.Record.GoalsAgainst,
                x.GoalDifference,
                x.Points))
            .ToList();

    /// <summary>
    /// Builds a team's record from individual match scores (used by tests and as a reference implementation).
    /// </summary>
    public static IReadOnlyList<TeamRecord> FromMatches(
        IReadOnlyDictionary<Guid, string> teams,
        IEnumerable<(Guid HomeTeamId, Guid AwayTeamId, int HomeGoals, int AwayGoals)> finishedMatches)
    {
        var acc = teams.ToDictionary(t => t.Key, _ => new int[6]); // played, won, drawn, lost, gf, ga
        foreach (var m in finishedMatches)
        {
            Apply(acc[m.HomeTeamId], m.HomeGoals, m.AwayGoals);
            Apply(acc[m.AwayTeamId], m.AwayGoals, m.HomeGoals);
        }

        return acc.Select(kv => new TeamRecord(kv.Key, teams[kv.Key], kv.Value[0], kv.Value[1], kv.Value[2], kv.Value[3], kv.Value[4], kv.Value[5]))
                  .ToList();

        static void Apply(int[] s, int scored, int conceded)
        {
            s[0]++;
            if (scored > conceded) s[1]++;
            else if (scored == conceded) s[2]++;
            else s[3]++;
            s[4] += scored;
            s[5] += conceded;
        }
    }
}
