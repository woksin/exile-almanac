using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Recap;

/// <summary>Short ways to write down what was played.</summary>
static class Play
{
    public static readonly Area Map = new("MapTest", "Test Map", 0, 80, AreaKind.Map);
    public static readonly Area OtherMap = new("MapOther", "Other Map", 0, 80, AreaKind.Map);
    public static readonly Area Coast = new("G1_1", "The Coast", 1, 1, AreaKind.Campaign);
    public static readonly Area Town = new("G1_town", "The Town", 1, 1, AreaKind.Town);

    public static DateTimeOffset Noon(int day) => new(new DateTime(2026, 12, day, 12, 0, 0, DateTimeKind.Local));

    /// <summary>One stay; each starting time is its own session unless another is given. Deaths are in minutes after entering.</summary>
    public static Visit Stay(Area area, DateTimeOffset at, int minutes, int[]? deaths = null, int level = 0, DateTimeOffset? session = null, long instance = 0) => new(
        PlaySessionId.For(session ?? at), area, area.Level, instance == 0 ? at.Ticks : instance, at, at.AddMinutes(minutes), "Wayfarer", false, level,
        [.. (deaths ?? []).Select(minute => at.AddMinutes(minute))], level == 0 ? [] : [new(level, "Monk", at)], []);
}
