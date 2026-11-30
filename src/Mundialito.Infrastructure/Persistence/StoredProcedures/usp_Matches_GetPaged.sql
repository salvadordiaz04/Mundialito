CREATE OR ALTER PROCEDURE dbo.usp_Matches_GetPaged
    @DateFrom  DATETIME2        = NULL,
    @DateTo    DATETIME2        = NULL,
    @TeamId    UNIQUEIDENTIFIER = NULL,
    @Status    NVARCHAR(20)     = NULL,
    @SortBy    VARCHAR(30)      = 'scheduledat',
    @SortDesc  BIT              = 0,
    @Offset    INT              = 0,
    @PageSize  INT              = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(*)
    FROM dbo.Matches m
    WHERE (@DateFrom IS NULL OR m.ScheduledAtUtc >= @DateFrom)
      AND (@DateTo IS NULL OR m.ScheduledAtUtc <= @DateTo)
      AND (@TeamId IS NULL OR m.HomeTeamId = @TeamId OR m.AwayTeamId = @TeamId)
      AND (@Status IS NULL OR m.Status = @Status);

    WITH Rows AS (
        SELECT m.Id, m.HomeTeamId, ht.Name AS HomeTeamName, m.AwayTeamId, awt.Name AS AwayTeamName,
               m.ScheduledAtUtc, m.Venue, m.Status, m.HomeGoals, m.AwayGoals
        FROM dbo.Matches m
        INNER JOIN dbo.Teams ht  ON ht.Id  = m.HomeTeamId
        INNER JOIN dbo.Teams awt ON awt.Id = m.AwayTeamId
        WHERE (@DateFrom IS NULL OR m.ScheduledAtUtc >= @DateFrom)
          AND (@DateTo IS NULL OR m.ScheduledAtUtc <= @DateTo)
          AND (@TeamId IS NULL OR m.HomeTeamId = @TeamId OR m.AwayTeamId = @TeamId)
          AND (@Status IS NULL OR m.Status = @Status)
    )
    SELECT Id, HomeTeamId, HomeTeamName, AwayTeamId, AwayTeamName,
           ScheduledAtUtc, Venue, Status, HomeGoals, AwayGoals
    FROM Rows
    ORDER BY
        CASE WHEN @SortDesc = 0 AND @SortBy = 'scheduledat' THEN ScheduledAtUtc END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'scheduledat' THEN ScheduledAtUtc END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'status'      THEN Status         END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'status'      THEN Status         END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'hometeam'    THEN HomeTeamName   END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'hometeam'    THEN HomeTeamName   END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'awayteam'    THEN AwayTeamName   END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'awayteam'    THEN AwayTeamName   END DESC,
        Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
