using System.Collections.Frozen;

namespace ExileAlmanac.Atlas.Bosses;

/// <summary>
/// The areas the almanac treats as boss arenas.
/// Source: the game's area table as exported by RePoE (world_areas.json, the same export areas.json was made from).
/// </summary>
internal static class BossArenas
{
    // Every area the export tags pinnacle_boss.
    static readonly FrozenSet<string> _pinnacle = new[]
    {
        "MapUberBoss_Monolith", "MapUberBoss_FallenStar", "MapUberBoss_Delirium", "MapUberBoss_Ritual", "MapUberBoss_Divinity",
        "BreachDomain_01", "Abyss_Pinnacle", "Conquerors_Castle_Vampire_Arena"
    }.ToFrozenSet(StringComparer.Ordinal);

    // Areas without that tag whose own code says Boss and which list a boss monster. Nothing in the export says that the
    // boss is all there is inside, so the screen says so. The citadels are left out: they are maps with a boss, without the tag.
    static readonly FrozenSet<string> _named = new[]
    {
        "Abyss_Boss1", "Abyss_Boss2", "RitualLeagueBoss", "ChayulaLeague_TowerBoss", "ExpeditionLeagueBoss",
        "ExpeditionSubArea_OlrothBoss", "ExpeditionSubArea_UhtredBoss", "ExpeditionSubArea_VoranaBoss",
        "ExpeditionSubArea_MedvedBoss", "ExpeditionSubArea_BlackKnightBoss"
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Whether the game's data marks an area as a pinnacle boss fight.</summary>
    /// <param name="code">The area code.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool IsPinnacle(string code) => _pinnacle.Contains(code);

    /// <summary>Whether an area counts as a boss arena.</summary>
    /// <param name="code">The area code.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool Contains(string code) => _pinnacle.Contains(code) || _named.Contains(code);

    /// <summary>Whether a try is in a boss arena.</summary>
    /// <param name="tryId">The try's identity.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool Holds(string tryId) => Contains(tryId.Split(':')[0]);
}
