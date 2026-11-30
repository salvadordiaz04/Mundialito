CREATE OR ALTER PROCEDURE dbo.usp_Teams_GetPaged
    @Name      NVARCHAR(100) = NULL,
    @City      NVARCHAR(100) = NULL,
    @SortBy    VARCHAR(30)   = 'name',
    @SortDesc  BIT           = 0,
    @Offset    INT           = 0,
    @PageSize  INT           = 10
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(*)
    FROM dbo.Teams t
    WHERE (@Name IS NULL OR t.Name LIKE '%' + @Name + '%')
      AND (@City IS NULL OR t.City LIKE '%' + @City + '%');

    WITH Rows AS (
        SELECT t.Id, t.Name, t.City,
               (SELECT COUNT(*) FROM dbo.Players p WHERE p.TeamId = t.Id) AS PlayerCount,
               t.CreatedAtUtc
        FROM dbo.Teams t
        WHERE (@Name IS NULL OR t.Name LIKE '%' + @Name + '%')
          AND (@City IS NULL OR t.City LIKE '%' + @City + '%')
    )
    SELECT Id, Name, City, PlayerCount, CreatedAtUtc
    FROM Rows
    ORDER BY
        CASE WHEN @SortDesc = 0 AND @SortBy = 'name'        THEN Name         END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'name'        THEN Name         END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'city'        THEN City         END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'city'        THEN City         END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'createdat'   THEN CreatedAtUtc END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'createdat'   THEN CreatedAtUtc END DESC,
        CASE WHEN @SortDesc = 0 AND @SortBy = 'playercount' THEN PlayerCount  END ASC,
        CASE WHEN @SortDesc = 1 AND @SortBy = 'playercount' THEN PlayerCount  END DESC,
        Id
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;
END
