CREATE OR ALTER PROCEDURE dbo.usp_Players_GetPaged
    @TeamId    UNIQUEIDENTIFIER = NULL,
    @Name      NVARCHAR(80)     = NULL,
    @Position  NVARCHAR(20)     = NULL,
    @SortBy    VARCHAR(30)      = 'lastname',
    @SortDesc  BIT              = 0,
    @Offset    INT              = 0,
    @PageSize  INT              = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(*)
    FROM dbo.Players p
    WHERE (@TeamId IS NULL OR p.TeamId = @TeamId)
      AND (@Name IS NULL OR p.FirstName LIKE '%' + @Name + '%' OR p.LastName LIKE '%' + @Name + '%')
      AND (@Position IS NULL OR p.Position = @Position);

    WITH Rows AS (
        SELECT p.Id, p.TeamId, t.Name AS TeamName, p.FirstName, p.LastName, p.ShirtNumber, p.Position,
               (SELECT COUNT(*) FROM dbo.Goals g WHERE g.PlayerId = p.Id) AS Goals
        FROM dbo.Players p
        INNER JOIN dbo.Teams t ON t.Id = p.TeamId
        WHERE (@TeamId IS NULL OR p.TeamId = @TeamId)
          AND (@Name IS NULL OR p.FirstName LIKE '%' + @Name + '%' OR p.LastName LIKE '%' + @Name + '%')
          AND (@Position IS NULL OR p.Position = @Position)
    )
    SELECT Id, TeamId, TeamName, FirstName, LastName, ShirtNumber, Position, Goals
    FROM Rows
    ORDER BY
        CASE WHEN @SortDesc = 0 AND @SortBy = 'lastname'    THEN LastName    END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'lastname'    THEN LastName    END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'firstname'   THEN FirstName   END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'firstname'   THEN FirstName   END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'shirtnumber' THEN ShirtNumber END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'shirtnumber' THEN ShirtNumber END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'position'    THEN Position    END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'position'    THEN Position    END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'goals'       THEN Goals       END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'goals'       THEN Goals       END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'teamname'    THEN TeamName    END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'teamname'    THEN TeamName    END DESC,
        Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
