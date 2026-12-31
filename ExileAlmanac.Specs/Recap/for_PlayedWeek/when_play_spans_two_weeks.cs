using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Recap.Weeks;

namespace ExileAlmanac.Specs.Recap.for_PlayedWeek;

public class when_play_spans_two_weeks : Specification
{
    // A Sunday and the Monday after it, at noon local time.
    static readonly DateTimeOffset _sunday = new(new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Local));
    static readonly Area _map = new("MapTest", "Test Map", 0, 80, AreaKind.Map);
    static readonly Area _other = new("MapOther", "Other Map", 0, 80, AreaKind.Map);
    PlayedWeek[] _weeks = null!;

    void Because() => _weeks = [.. PlayedWeek.Build([Stay(_map, _sunday, 10), Stay(_map, _sunday.AddDays(1), 20), Stay(_other, _sunday.AddDays(1).AddHours(1), 5)], [], [])];

    static Visit Stay(Area area, DateTimeOffset at, int minutes) => new(
        PlaySessionId.For(at), area, area.Level, 1, at, at.AddMinutes(minutes), "Wayfarer", false, 80, [], [], []);

    [Fact] void should_split_them_newest_first() => _weeks.Select(week => week.Id).ShouldEqual(["2026-12-21", "2026-12-14"]);
    [Fact] void should_put_time_on_the_right_day() => (_weeks[0].Days[0], _weeks[1].Days[6]).ShouldEqual((25 * 60, 10 * 60));
    [Fact] void should_only_list_an_area_in_the_week_it_was_first_seen() => _weeks[0].FirstSeen.ShouldEqual(["Other Map"]);
}
