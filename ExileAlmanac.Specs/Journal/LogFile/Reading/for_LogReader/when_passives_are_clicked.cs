using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions.PassiveClicks;

namespace ExileAlmanac.Specs.Journal.LogFile.Reading.for_LogReader;

public class when_passives_are_clicked : Specification
{
    readonly LogReader _reader = new(TimeZoneInfo.Utc);

    void Because()
    {
        Say("19:00:01", "Generating level 10 area \"G1_11\" with seed 7");
        Say("19:00:05", "Successfully allocated passive skill id: ranged31, name: Careful Aim");
        Say("19:00:06", "Successfully allocated passive skill id: physical14, name: Точный удар");
        Say("19:00:09", "Successfully unallocated passive skill id: ranged31, name: Careful Aim");
        Say("19:00:10", "#Someone: Successfully allocated passive skill id: ranged31, name: Careful Aim");
        Say("21:00:00", "Successfully allocated passive skill id: ranged31, name: Careful Aim");
    }

    [Fact] void should_read_the_clicks_in_order_whatever_the_language() => _reader.Sessions.Single().PassiveClicks.Select(click => (click.TakenBack, click.PassiveId, click.Name))
        .ShouldContainOnly((false, "ranged31", "Careful Aim"), (false, "physical14", "Точный удар"), (true, "ranged31", "Careful Aim"), (false, "ranged31", "Careful Aim"));
    [Fact] void should_not_start_or_stretch_a_session() => _reader.Sessions.Single().LastSeenAt.ShouldEqual(new DateTimeOffset(2026, 1, 2, 19, 0, 10, TimeSpan.Zero));
    [Fact] void should_count_them_in_the_check() => _reader.Check.Counts.Where(row => row.Kind is LogLineKind.PassivePicked or LogLineKind.PassiveTakenBack).Select(row => row.Count).ShouldContainOnly(3L, 1L);

    void Say(string time, string text) => _reader.Read($"2026/01/02 {time} 123 123abc [INFO Client 987] {text}");
}
