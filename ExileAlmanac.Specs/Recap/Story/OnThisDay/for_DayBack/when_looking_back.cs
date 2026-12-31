using ExileAlmanac.Recap.Story.OnThisDay;
using static ExileAlmanac.Specs.Recap.Play;

namespace ExileAlmanac.Specs.Recap.Story.OnThisDay.for_DayBack;

public class when_looking_back : Specification
{
    DayBack[] _days = null!;

    void Because() => _days = [.. DayBack.Build(
        [Stay(Map, Noon(20).AddMonths(-4), 30), Stay(Map, Noon(13), 20, [5], 81), Stay(OtherMap, Noon(13).AddHours(1), 10), Stay(Coast, Noon(14), 60)],
        [], [], Noon(20).LocalDateTime.Date)];

    [Fact] void should_leave_out_days_without_anything() => _days.Select(day => day.Id).ShouldEqual([DaysAgo.Week, DaysAgo.FourMonths]);
    [Fact] void should_only_count_that_day() => (_days[0].Seconds, _days[0].Maps, _days[0].Deaths).ShouldEqual((30 * 60, 2, 1));
    [Fact] void should_name_the_highest_level() => (_days[0].TopLevel, _days[0].TopCharacter).ShouldEqual((81, "Wayfarer"));
    [Fact] void should_only_list_areas_never_seen_before() => _days[0].FirstSeen.ShouldEqual(["Other Map"]);
}
