CREATE OR ALTER PROCEDURE dbo.usp_Idempotency_Get
    @Key NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT [Key], RequestPath, RequestHash, StatusCode, ResponseBody, Location, CreatedAtUtc
    FROM dbo.IdempotencyRecords
    WHERE [Key] = @Key;
END
