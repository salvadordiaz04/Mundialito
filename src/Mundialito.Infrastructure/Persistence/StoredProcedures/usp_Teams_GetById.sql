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
