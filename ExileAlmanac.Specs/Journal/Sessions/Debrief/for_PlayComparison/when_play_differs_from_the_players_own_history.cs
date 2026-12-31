using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Sessions.Debrief;

namespace ExileAlmanac.Specs.Journal.Sessions.Debrief.for_PlayComparison;

public class when_play_differs_from_the_players_own_history : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    PlayComparison[] _changes = [];

    void Because() => _changes = PlayComparison.Find(
        new(1200, 4), [new(600, 0), new(300, 1), new(3600, 0)],
        [Run(0, 40), Run(-1, 70), Run(-2, 60), Run(-3, 80), Run(-4, 15, 71), Run(-5, 20, character: "Scout"), Run(1, 10)],
        [], new(_start, _start.AddMinutes(20)));

    [Fact] void should_compare_the_duration_and_deaths_to_the_medians_not_a_single_outing() =>
        _changes.Where(change => change.Measure is ComparedMeasure.Duration or ComparedMeasure.Deaths).Select(change => (change.Recorded, change.Typical))
            .ShouldEqual([(1200d, 600d), (4d, 0d)]);

    [Fact] void should_mark_the_best_time_among_earlier_runs_of_the_same_map_level_and_character() =>
        _changes.Single(change => change.Measure == ComparedMeasure.MapTime).ShouldEqual(new(ComparedMeasure.MapTime, "Demo Map", 70, 40, 70, 3, true));

    static MapRun Run(int day, int seconds, int level = 70, string character = "Wayfarer")
    {
        var at = _start.AddDays(day);
        return new($"map:{day}", "MapDemo", "Demo Map", level, character, at, at.AddSeconds(seconds), seconds, 1, 0, 0, Guid.Empty, "", false, 0, "", TimeStanding.Counts);
    }
}
