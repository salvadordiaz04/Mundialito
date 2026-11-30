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
