using ExileAlmanac.Atlas.Bosses.TakingBack;
using ExileAlmanac.Atlas.Bosses.Winning;

namespace ExileAlmanac.Atlas.Bosses;

/// <summary>What the player last said about winning a try. The log never says who won.</summary>
/// <param name="Id">The try.</param>
/// <param name="Won">Whether the boss was beaten.</param>
/// <param name="Note">What worked, in the player's words.</param>
[ReadModel]
public record BossWin(BossTryId Id, bool Won, string Note)
{
    public static BossWin Reduce(BossDefeated defeated, BossWin? current, EventContext context) => new(context.EventSourceId.Value, true, defeated.Note);

    public static BossWin Reduce(BossDefeatRecordedByMistake mistake, BossWin? current, EventContext context) => new(context.EventSourceId.Value, false, string.Empty);
}
