using ExileAlmanac.Journal.LogFile.Reading;

namespace ExileAlmanac.Specs.Journal.LogFile.Reading.for_LogReader;

public class when_checking_recognized_lines : Specification
{
    static readonly DateTimeOffset _start = new(2026, 1, 2, 19, 0, 0, TimeSpan.Zero);
    readonly LogReader _reader = new(TimeZoneInfo.Utc);

    void Because()
    {
        _reader.Read("2026/01/02 19:00:00 ***** LOG FILE OPENING *****");
        _reader.Read("2026/01/02 19:00:01 123 123abc [INFO Client 987] Generating level 10 area \"G1_11\" with seed 1");
        _reader.Read("2026/01/02 19:00:02 123 123abc [DEBUG Client 987] [SCENE] Set Source [Hunting Grounds]");
        _reader.Read("2026/01/02 19:00:03 123 123abc [INFO Client 987] [SCENE] Set Source [(null)]");
        _reader.Read("2026/01/02 19:00:03 123 123abc [INFO Client 987] : River (Witch) is now level 12");
        _reader.Read("2026/01/02 19:00:04 123 123abc [INFO Client 987] : River has been slain.");
        _reader.Read("2026/01/02 19:00:05 123 123abc [INFO Client 987] : River has received 10 to Spirit.");
        _reader.Read("2026/01/02 19:00:06 123 123abc [INFO Client 987] : You have received 10 to Spirit.");
    }

    [Theory]
    [InlineData(LogLineKind.Opening, 1, 0)]
    [InlineData(LogLineKind.Area, 1, 1)]
    [InlineData(LogLineKind.AreaName, 1, 2)]
    [InlineData(LogLineKind.Level, 1, 3)]
    [InlineData(LogLineKind.Death, 1, 4)]
    [InlineData(LogLineKind.Reward, 2, 6)]
    void should_count_the_lines_and_when_they_were_last_seen(LogLineKind kind, long count, int second) =>
        _reader.Check.Counts.Single(line => line.Kind == kind).ShouldEqual(new LogLineCount(kind, count, _start.AddSeconds(second)));

    [Fact] void should_not_claim_a_problem() => _reader.Check.Findings.ShouldBeEmpty();
    [Fact] void should_keep_area_names_out_of_the_play_entries() => _reader.Sessions.Single().Entries.Count.ShouldEqual(5);
}
