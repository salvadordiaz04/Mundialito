-- One row per team with played/won/drawn/lost and goals.
-- Points and ordering are applied by the domain (StandingsCalculator) so the rules live in one place.
CREATE OR ALTER PROCEDURE dbo.usp_Standings_GetTeamRecords
AS
BEGIN
    SET NOCOUNT ON;

    WITH Results AS (
        SELECT HomeTeamId AS TeamId, HomeGoals AS GoalsFor, AwayGoals AS GoalsAgainst
        FROM dbo.Matches WHERE Status = 'Finished'
        UNION ALL
        SELECT AwayTeamId, AwayGoals, HomeGoals
        FROM dbo.Matches WHERE Status = 'Finished'
    )
    SELECT t.Id AS TeamId,
           t.Name AS TeamName,
           COUNT(r.TeamId) AS Played,
           ISNULL(SUM(CASE WHEN r.GoalsFor > r.GoalsAgainst THEN 1 ELSE 0 END), 0) AS Won,
           ISNULL(SUM(CASE WHEN r.GoalsFor = r.GoalsAgainst THEN 1 ELSE 0 END), 0) AS Drawn,
           ISNULL(SUM(CASE WHEN r.GoalsFor < r.GoalsAgainst THEN 1 ELSE 0 END), 0) AS Lost,
           ISNULL(SUM(r.GoalsFor), 0) AS GoalsFor,
           ISNULL(SUM(r.GoalsAgainst), 0) AS GoalsAgainst
    FROM dbo.Teams t
    LEFT JOIN Results r ON r.TeamId = t.Id
    GROUP BY t.Id, t.Name;
END
