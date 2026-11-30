-- Mundialito: all read-side stored procedures.
-- Optional: the API deploys these automatically on startup. Run this in SSMS only if you want to deploy them manually.
USE Mundialito;
GO

-- usp_Idempotency_Get.sql
CREATE OR ALTER PROCEDURE dbo.usp_Idempotency_Get
    @Key NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Key], RequestPath, RequestHash, StatusCode, ResponseBody, Location, CreatedAtUtc
    FROM dbo.IdempotencyRecords
    WHERE [Key] = @Key;
END

GO

-- usp_Idempotency_Insert.sql
-- Returns 1 when the record was stored, 0 when the key already existed (a concurrent request won).
CREATE OR ALTER PROCEDURE dbo.usp_Idempotency_Insert
    @Key          NVARCHAR(100),
    @RequestPath  NVARCHAR(300),
    @RequestHash  NVARCHAR(64),
    @StatusCode   INT,
    @ResponseBody NVARCHAR(MAX) = NULL,
    @Location     NVARCHAR(300) = NULL,
    @CreatedAtUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        INSERT INTO dbo.IdempotencyRecords ([Key], RequestPath, RequestHash, StatusCode, ResponseBody, Location, CreatedAtUtc)
        VALUES (@Key, @RequestPath, @RequestHash, @StatusCode, @ResponseBody, @Location, @CreatedAtUtc);
        SELECT CAST(1 AS BIT);
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() IN (2601, 2627)
            SELECT CAST(0 AS BIT);
        ELSE
            THROW;
    END CATCH
END

GO

-- usp_Matches_GetById.sql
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

GO

-- usp_Matches_GetPaged.sql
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

GO

-- usp_Players_GetById.sql
CREATE OR ALTER PROCEDURE dbo.usp_Players_GetById
    @PlayerId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.Id, p.TeamId, t.Name AS TeamName, p.FirstName, p.LastName, p.ShirtNumber, p.Position,
           (SELECT COUNT(*) FROM dbo.Goals g WHERE g.PlayerId = p.Id) AS Goals
    FROM dbo.Players p
    INNER JOIN dbo.Teams t ON t.Id = p.TeamId
    WHERE p.Id = @PlayerId;
END

GO

-- usp_Players_GetPaged.sql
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

GO

-- usp_Standings_GetTeamRecords.sql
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

GO

-- usp_Teams_GetById.sql
CREATE OR ALTER PROCEDURE dbo.usp_Teams_GetById
    @TeamId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT t.Id, t.Name, t.City,
           (SELECT COUNT(*) FROM dbo.Players p WHERE p.TeamId = t.Id) AS PlayerCount,
           t.CreatedAtUtc
    FROM dbo.Teams t
    WHERE t.Id = @TeamId;
END

GO

-- usp_Teams_GetPaged.sql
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

GO

-- usp_TopScorers_GetPaged.sql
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

GO
