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
