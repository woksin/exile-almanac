using ExileAlmanac.Atlas.Bosses;
using ExileAlmanac.Demo.Filling;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Demo.Filling.for_InventedLog;

public class when_reading_an_invented_log : Specification
{
    readonly List<(string[] Lines, LogReader Reader)> _logs = [];

    void Because()
    {
        // The play depends on the day of the week and the time of day, so try every day, early and late.
        for (var day = 1; day <= 7; day++)
        {
            foreach (var hour in new[] { 0, 9, 21 })
            {
                var lines = InventedLog.Write(new(2026, 6, day, hour, 20, 0));
                var reader = new LogReader(TimeZoneInfo.Utc);
                foreach (var line in lines)
                    reader.Read(line);
                _logs.Add((lines, reader));
            }
        }
    }

    [Fact] void should_leave_no_line_unread() => _logs.All(log =>
        Entries(log.Reader).Count() + log.Reader.Sessions.Sum(session => session.PassiveClicks.Count) == log.Lines.Count(line => !line.EndsWith("LOG FILE OPENING *****", StringComparison.Ordinal) && !line.Contains("[SCENE]", StringComparison.Ordinal))).ShouldBeTrue();
    [Fact] void should_have_play_on_at_least_24_days() => _logs.All(log => log.Reader.Sessions.Select(session => session.StartedAt.Date).Distinct().Count() >= 24).ShouldBeTrue();
    [Fact] void should_have_deaths() => _logs.All(log => Entries(log.Reader).Any(entry => entry.Kind == PlayEntryKind.Death)).ShouldBeTrue();
    [Fact] void should_have_boss_fights() => _logs.All(log => Entries(log.Reader).Any(entry => entry.Kind == PlayEntryKind.Area && BossArenas.Holds(entry.Subject))).ShouldBeTrue();
    [Fact] void should_have_maps_before_the_first_boss_fight() => _logs.All(log =>
        Entries(log.Reader).TakeWhile(entry => !BossArenas.Holds(entry.Subject)).Any(entry => entry.Subject.StartsWith("Map", StringComparison.Ordinal))).ShouldBeTrue();
    [Fact] void should_name_two_characters() => _logs.All(log => log.Reader.Names.Count == 2).ShouldBeTrue();

    static IEnumerable<PlayEntry> Entries(LogReader reader) => reader.Sessions.SelectMany(session => session.Entries);
}
