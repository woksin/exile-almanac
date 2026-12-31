using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.LogFile.Reading.for_LogReader;

public class when_reading_an_evening_of_play : Specification
{
    const string Prefix = " 1234567 2caa1afc [INFO Client 17128] ";
    LogReader _reader = null!;

    void Establish() => _reader = new(TimeZoneInfo.Utc);

    void Because()
    {
        foreach (var line in new[]
        {
            "2026/12/11 20:00:00 ***** LOG FILE OPENING *****",
            "2026/12/11 20:00:05 1234567 2caa1afc [DEBUG Client 17128] Generating level 1 area \"G1_1\" with seed 2391112233",
            "2026/12/11 20:06:00" + Prefix + ": Wayfarer (Monk) is now level 2",
            "2026/12/11 20:07:00" + Prefix + "@From Somebody: Wayfarer has been slain.",
            "2026/12/11 20:07:30" + Prefix + "#Somebody: hello",
            "2026/12/11 20:08:00" + Prefix + ": Wayfarer has been slain.",
            "2026/12/11 20:09:00" + Prefix + ": You have received 2 Passive Skill Points.",
            "not a log line",
            "2026/12/11 22:30:00 1234567 2caa1afc [DEBUG Client 17128] Generating level 2 area \"G1_2\" with seed 77"
        })
        {
            _reader.Read(line);
        }
    }

    [Fact] void should_split_at_the_long_pause() => _reader.Sessions.Count.ShouldEqual(2);
    [Fact] void should_keep_only_what_the_client_itself_wrote() =>
        _reader.Sessions[0].Entries.Select(entry => entry.Kind).ShouldEqual([PlayEntryKind.Area, PlayEntryKind.Level, PlayEntryKind.Death, PlayEntryKind.Reward]);
    [Fact] void should_read_the_area_and_its_instance() => _reader.Sessions[0].Entries[0].ShouldEqual(
        new PlayEntry(PlayEntryKind.Area, new(2026, 12, 11, 20, 0, 5, TimeSpan.Zero), "G1_1", Number: 1, Instance: 2391112233));
    [Fact] void should_know_the_name_with_its_class_and_level() =>
        _reader.Names.Single().ShouldEqual(new MentionedName("Wayfarer", "Monk", 2, 2, new(2026, 12, 11, 20, 8, 0, TimeSpan.Zero)));
    [Fact] void should_only_leave_the_last_session_open() => _reader.Sessions.Select(session => session.IsLast).ShouldEqual([false, true]);
}
