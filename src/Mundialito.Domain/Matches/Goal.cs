using Mundialito.Domain.Common;

namespace Mundialito.Domain.Matches;

public sealed class Goal : Entity
{
    private Goal(Guid id, Guid matchId, Guid playerId, Guid teamId, int minute) : base(id)
    {
        MatchId = matchId;
        PlayerId = playerId;
        TeamId = teamId;
        Minute = minute;
    }

    private Goal() { }

    public Guid MatchId { get; private set; }
    public Guid PlayerId { get; private set; }
    public Guid TeamId { get; private set; }
    public int Minute { get; private set; }

    internal static Goal Create(Guid matchId, Guid playerId, Guid teamId, int minute) =>
        new(Guid.NewGuid(), matchId, playerId, teamId, minute);
}
