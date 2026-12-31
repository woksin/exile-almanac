using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Atlas.Bosses.for_BossFight;

static class TestTries
{
    public const string Arena = "MapUberBoss_Monolith";
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    public static Visit Stay(string code, long instance, int from, int to, int deaths = 0) => new(
        PlaySessionId.For(_start), new(code, code, 0, 80, AreaKind.Map), 80, instance, _start.AddMinutes(from), _start.AddMinutes(to), "Wayfarer", false, 90,
        [.. Enumerable.Range(0, deaths).Select(_ => _start.AddMinutes(from))], [], []);
}
