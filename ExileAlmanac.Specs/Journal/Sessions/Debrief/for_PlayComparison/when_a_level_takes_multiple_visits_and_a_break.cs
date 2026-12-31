using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Debrief;

namespace ExileAlmanac.Specs.Journal.Sessions.Debrief.for_PlayComparison;

public class when_a_level_takes_multiple_visits_and_a_break : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    PlayComparison[] _changes = [];

    void Because() => _changes = PlayComparison.Find(new(1200, 0), [], [],
        [Stay(-40, -20, 2, 3, 4, 5), Stay(-20, -15), Stay(-15, -5, assumed: true), Stay(0, 20, 6)], new(_start, _start.AddMinutes(20)));

    [Fact] void should_compare_only_identified_play_between_consecutive_levels() =>
        _changes.ShouldEqual([new PlayComparison(ComparedMeasure.LevelTime, "Wayfarer", 6, 1800, 300, 3, false)]);

    static Visit Stay(int entered, int left, params int[] levels) => Stay(entered, left, false, levels);

    static Visit Stay(int entered, int left, bool assumed, params int[] levels) => new(
        new(Guid.NewGuid()), AreaCatalog.Find("G1_1"), 2, 1, _start.AddMinutes(entered), _start.AddMinutes(left), "Wayfarer", assumed, 0, [],
        [.. levels.Select((level, index) => new LevelGained(level, "Monk", _start.AddMinutes(levels.Length == 1 ? left : entered + index * 5)))], []);
}
