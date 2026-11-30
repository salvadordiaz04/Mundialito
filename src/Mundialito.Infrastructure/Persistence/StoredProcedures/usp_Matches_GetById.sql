CREATE OR ALTER PROCEDURE dbo.usp_Matches_GetById
    @MatchId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT m.Id, m.HomeTeamId, ht.Name AS HomeTeamName, m.AwayTeamId, awt.Name AS AwayTeamName,
           m.ScheduledAtUtc, m.Venue, m.Status, m.HomeGoals, m.AwayGoals
    FROM dbo.Matches m
    INNER JOIN dbo.Teams ht  ON ht.Id  = m.HomeTeamId
    INNER JOIN dbo.Teams awt ON awt.Id = m.AwayTeamId
    WHERE m.Id = @MatchId;

    SELECT g.PlayerId, p.FirstName + ' ' + p.LastName AS PlayerName, g.TeamId, t.Name AS TeamName, g.Minute
    FROM dbo.Goals g
    INNER JOIN dbo.Players p ON p.Id = g.PlayerId
    INNER JOIN dbo.Teams t   ON t.Id = g.TeamId
    WHERE g.MatchId = @MatchId
    ORDER BY g.Minute;
END
