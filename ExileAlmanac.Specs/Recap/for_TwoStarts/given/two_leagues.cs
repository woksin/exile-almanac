using ExileAlmanac.Journal.Markers.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Recap.ThenAndNow;
using static ExileAlmanac.Specs.Recap.Play;

namespace ExileAlmanac.Specs.Recap.for_TwoStarts.given;

/// <summary>Two marked leagues: the earlier with three maps over three days, the later with one.</summary>
public class two_leagues : Specification
{
    protected static readonly DayMark[] _marks = [new("1", "2026-12-01", "New league"), new("2", "2026-12-10", "Next League")];
    protected static readonly Visit[] _visits =
    [
        Stay(Map, Noon(1), 60, deaths: [30], level: 10),
        Stay(Map, Noon(2), 60, level: 20),
        Stay(Map, Noon(3), 60, level: 30),
        Stay(Map, Noon(10), 90, deaths: [10, 20], level: 15)
    ];

    protected static TwoStarts Compare(string clock) => TwoStarts.Build("default", "default", clock, 0, _visits, _marks, []).Single();

    protected static double? AtNow(StartSide side, StartMeasure measure) => side.Lines.Single(line => line.Measure == measure).AtNow;
}
