using ExileAlmanac.Atlas.Bests.InSession;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Atlas.Bests.InSession.for_NewBest;

public class when_a_session_beats_earlier_times : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _faster = Map("Faster");
    static readonly Area _slower = Map("Slower");
    static readonly Area _first = Map("First");
    static readonly Area _deadly = Map("Deadly");
    NewBest[] _bests = null!;

    void Because() => _bests =
    [
        .. NewBest.Build(
            PlaySessionId.For(_start.AddDays(1)).Value,
            [
                Run(0, _faster, 1, 300), Run(0, _slower, 2, 300), Run(0, _deadly, 3, 300),
                Run(1, _faster, 1, 250), Run(1, _faster, 2, 200), Run(1, _slower, 3, 400), Run(1, _first, 4, 100), Run(1, _deadly, 5, 100, died: true),
                Run(2, _faster, 1, 90), Run(2, _slower, 2, 90)
            ],
            [])
    ];

    static Area Map(string name) => new($"Map{name}", name, 0, 80, AreaKind.Map);

    static Visit Run(int day, Area area, int hour, int seconds, bool died = false) => new(
        PlaySessionId.For(_start.AddDays(day)), area, 80, (day * 10) + hour, _start.AddDays(day).AddHours(hour), _start.AddDays(day).AddHours(hour).AddSeconds(seconds),
        "Wayfarer", false, 80, died ? [_start.AddDays(day).AddHours(hour)] : [], [], []);

    [Fact] void should_only_show_the_fastest_time_that_beat_an_earlier_session() =>
        _bests.ShouldEqual([new NewBest("MapFaster", "Faster", AreaKind.Map, 200, 300, 1)]);
}
