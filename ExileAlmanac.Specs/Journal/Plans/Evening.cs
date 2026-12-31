using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Journal.Plans;

/// <summary>Invented play, in minutes from noon.</summary>
static class Evening
{
    internal static readonly DateTimeOffset Noon = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _hideout = new("HideoutTest", "Test Hideout", 0, 1, AreaKind.Hideout);

    internal static Visit Map(int seed, int from, int to, string area = "Test Map", string character = "Wayfarer", int level = 80, params LevelGained[] levels) => new(
        PlaySessionId.For(Noon), new("MapTest", area, 0, 80, AreaKind.Map), 80, seed, Noon.AddMinutes(from), Noon.AddMinutes(to), character, false, level, [], levels, []);

    internal static Visit Hideout(int from, int to, int level = 80, string character = "Wayfarer") => new(
        PlaySessionId.For(Noon), _hideout, 1, 1, Noon.AddMinutes(from), Noon.AddMinutes(to), character, false, level, [], [], []);

    internal static LevelGained Gained(int level, int minute) => new(level, "Witch", Noon.AddMinutes(minute));

    internal static MapRun[] Runs(Visit[] visits, params Strategy[] strategies) => [.. MapRun.Build(visits, [], strategies, [])];
}
