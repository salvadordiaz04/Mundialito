namespace Mundialito.Infrastructure.Persistence;

/// <summary>Names of the stored procedures used by the read side (Dapper).</summary>
internal static class StoredProcedures
{
    public const string TeamsGetPaged = "dbo.usp_Teams_GetPaged";
    public const string TeamsGetById = "dbo.usp_Teams_GetById";
    public const string PlayersGetPaged = "dbo.usp_Players_GetPaged";
    public const string PlayersGetById = "dbo.usp_Players_GetById";
    public const string MatchesGetPaged = "dbo.usp_Matches_GetPaged";
    public const string MatchesGetById = "dbo.usp_Matches_GetById";
    public const string StandingsGetTeamRecords = "dbo.usp_Standings_GetTeamRecords";
    public const string TopScorersGetPaged = "dbo.usp_TopScorers_GetPaged";
    public const string IdempotencyGet = "dbo.usp_Idempotency_Get";
    public const string IdempotencyInsert = "dbo.usp_Idempotency_Insert";
}
