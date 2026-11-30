namespace Mundialito.Domain.Standings;

/// <summary>
/// Single source of truth for how points are awarded.
/// </summary>
public static class TournamentRules
{
    public const int PointsForWin = 3;
    public const int PointsForDraw = 1;
    public const int PointsForLoss = 0;

    public static int CalculatePoints(int won, int drawn, int lost) =>
        won * PointsForWin + drawn * PointsForDraw + lost * PointsForLoss;
}
