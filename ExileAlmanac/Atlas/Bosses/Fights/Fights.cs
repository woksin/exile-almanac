using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Atlas.Bosses.Fights;

/// <summary>One try at a boss, from first portal to last.</summary>
/// <param name="Id">The try.</param>
/// <param name="StartedAt">When the arena was first entered.</param>
/// <param name="Seconds">Time spent inside.</param>
/// <param name="Entries">How many times it was entered.</param>
/// <param name="Deaths">Deaths inside.</param>
/// <param name="AreaLevel">The arena's monster level.</param>
/// <param name="Character">Who fought, or empty when not known.</param>
/// <param name="CharacterAssumed">Whether the character is a guess.</param>
/// <param name="CharacterLevel">The character's level, or 0 when not known.</param>
/// <param name="Over">Whether the player has gone somewhere else since.</param>
/// <param name="Won">Whether the player said it was a win.</param>
/// <param name="Note">What the player said worked.</param>
/// <param name="MayBeWin">A guess: as long as usual or longer, without a death, and not marked as a win.</param>
public record BossTry(
    string Id, DateTimeOffset StartedAt, int Seconds, int Entries, int Deaths, int AreaLevel, string Character, bool CharacterAssumed, int CharacterLevel,
    bool Over, bool Won, string Note, bool MayBeWin);

/// <summary>The player's tries at one boss. Times leave out a try that may still be going on.</summary>
/// <param name="Id">The arena's code.</param>
/// <param name="AreaName">The arena.</param>
/// <param name="Pinnacle">Whether the game's data marks the arena as a pinnacle boss fight.</param>
/// <param name="Seconds">Time spent inside, over all tries.</param>
/// <param name="Deaths">Deaths over all tries.</param>
/// <param name="FirstAt">When the first try began.</param>
/// <param name="LastAt">When the latest try began.</param>
/// <param name="UsualSeconds">The middle length of a try.</param>
/// <param name="LongestSeconds">The longest try.</param>
/// <param name="LatestSeconds">The latest try.</param>
/// <param name="FirstTriesSeconds">The middle length of the first three tries. Nothing with fewer than six.</param>
/// <param name="LastTriesSeconds">The middle length of the last three.</param>
/// <param name="FirstTriesDeaths">Deaths in the first three.</param>
/// <param name="LastTriesDeaths">Deaths in the last three.</param>
/// <param name="Wins">Tries the player marked as won.</param>
/// <param name="TriesToFirstWin">Tries up to and with the first win.</param>
/// <param name="SecondsToFirstWin">Time inside up to and with the first win.</param>
/// <param name="TriesSinceFirstWin">Tries after the first win.</param>
/// <param name="Tries">The tries, oldest first.</param>
[ReadModel]
public record BossFight(
    string Id, string AreaName, bool Pinnacle, int Seconds, int Deaths, DateTimeOffset FirstAt, DateTimeOffset LastAt,
    int? UsualSeconds, int? LongestSeconds, int? LatestSeconds,
    int? FirstTriesSeconds, int? LastTriesSeconds, int? FirstTriesDeaths, int? LastTriesDeaths,
    int Wins, int? TriesToFirstWin, int? SecondsToFirstWin, int? TriesSinceFirstWin, IEnumerable<BossTry> Tries)
{
    const int Compared = 3;

    /// <summary>The player's boss fights, latest fought first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The fights, again after every change.</returns>
    public static ISubject<IEnumerable<BossFight>> AllBossFights(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<BossWin>(), Build).AsLiveQuery();

    internal static IEnumerable<BossFight> Build(Visit[] visits, IEnumerable<BossWin> wins)
    {
        var won = wins.Where(win => win.Won).ToDictionary(win => win.Id.Value);
        return [.. visits.Where(visit => BossArenas.Contains(visit.Area.Code))
            .GroupBy(visit => visit.Area)
            .Select(arena => Measure(arena.Key, [.. arena.GroupBy(MapRun.Identify).Select(stays => Join(stays.Key, [.. stays], visits[^1], won.GetValueOrDefault(stays.Key)))]))
            .OrderByDescending(fight => fight.LastAt)];
    }

    static BossTry Join(string id, Visit[] stays, Visit latest, BossWin? win) => new(
        id, stays[0].EnteredAt, (int)stays.Sum(stay => stay.Duration.TotalSeconds), stays.Length, stays.Sum(stay => stay.Deaths.Length), stays[0].AreaLevel,
        stays[^1].Character, stays[^1].CharacterAssumed, stays[^1].CharacterLevel, !ReferenceEquals(stays[^1], latest), win is not null, win?.Note ?? string.Empty, false);

    static BossFight Measure(Area arena, BossTry[] tries)
    {
        BossTry[] over = [.. tries.Where(attempt => attempt.Over)];
        var usual = Usual(over);
        var enough = over.Length >= 2 * Compared;
        var firstWin = Array.FindIndex(tries, attempt => attempt.Won);
        return new(
            arena.Code, arena.Name, BossArenas.IsPinnacle(arena.Code), tries.Sum(attempt => attempt.Seconds), tries.Sum(attempt => attempt.Deaths),
            tries[0].StartedAt, tries[^1].StartedAt,
            usual, over.Length == 0 ? null : over.Max(attempt => attempt.Seconds), over.Length == 0 ? null : over[^1].Seconds,
            enough ? Usual(over[..Compared]) : null, enough ? Usual(over[^Compared..]) : null,
            enough ? over[..Compared].Sum(attempt => attempt.Deaths) : null, enough ? over[^Compared..].Sum(attempt => attempt.Deaths) : null,
            tries.Count(attempt => attempt.Won),
            firstWin < 0 ? null : firstWin + 1, firstWin < 0 ? null : tries[..(firstWin + 1)].Sum(attempt => attempt.Seconds), firstWin < 0 ? null : tries.Length - firstWin - 1,
            [.. tries.Select(attempt => attempt with { MayBeWin = over.Length >= Compared && attempt.Over && !attempt.Won && attempt.Deaths == 0 && attempt.Seconds >= usual })]);
    }

    static int? Usual(IEnumerable<BossTry> tries) => TimeRules.Median(tries.Select(attempt => attempt.Seconds));
}
