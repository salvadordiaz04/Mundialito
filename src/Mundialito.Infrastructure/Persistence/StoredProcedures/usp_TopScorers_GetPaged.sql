CREATE OR ALTER PROCEDURE dbo.usp_TopScorers_GetPaged
    @TeamId    UNIQUEIDENTIFIER = NULL,
    @SortBy    VARCHAR(30)      = 'goals',
    @SortDesc  BIT              = 1,
    @Offset    INT              = 0,
    @PageSize  INT              = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(DISTINCT g.PlayerId)
    FROM dbo.Goals g
    WHERE (@TeamId IS NULL OR g.TeamId = @TeamId);

    WITH Scorers AS (
        SELECT p.Id AS PlayerId,
               p.FirstName + ' ' + p.LastName AS PlayerName,
               t.Id AS TeamId,
               t.Name AS TeamName,
               COUNT(g.Id) AS Goals
        FROM dbo.Goals g
        INNER JOIN dbo.Players p ON p.Id = g.PlayerId
        INNER JOIN dbo.Teams t   ON t.Id = g.TeamId
        WHERE (@TeamId IS NULL OR g.TeamId = @TeamId)
        GROUP BY p.Id, p.FirstName, p.LastName, t.Id, t.Name
    )
    SELECT CAST(RANK() OVER (ORDER BY Goals DESC) AS INT) AS [Rank],
           PlayerId, PlayerName, TeamId, TeamName, Goals
    FROM Scorers
    ORDER BY
        CASE WHEN @SortDesc = 0 AND @SortBy = 'goals'      THEN Goals      END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'goals'      THEN Goals      END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'playername' THEN PlayerName END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'playername' THEN PlayerName END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'teamname'   THEN TeamName   END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'teamname'   THEN TeamName   END DESC,
        PlayerName
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
