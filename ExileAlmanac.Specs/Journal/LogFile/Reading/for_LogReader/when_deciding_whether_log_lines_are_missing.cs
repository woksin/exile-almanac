using ExileAlmanac.Journal.LogFile.Reading;

namespace ExileAlmanac.Specs.Journal.LogFile.Reading.for_LogReader;

public class when_deciding_whether_log_lines_are_missing : Specification
{
    const string Opening = "***** LOG FILE OPENING *****";
    const string Header = "123 123abc [INFO Client 987] ";
    const string Area = Header + "Generating level 10 area \"G1_11\" with seed 1";
    readonly LogReader _reader = new(TimeZoneInfo.Utc);

    void Read(int minute, string text) => _reader.Read(FormattableString.Invariant($"{new DateTime(2026, 1, 1).AddMinutes(minute):yyyy/MM/dd HH:mm:ss} {text}"));

    [Theory]
    [InlineData(2, false)]
    [InlineData(5, true)]
    void should_need_several_openings_before_warning_that_no_areas_were_read(int openings, bool warn)
    {
        for (var index = 0; index < openings; index++)
            Read(index, Opening);

        _reader.Check.Findings.Any(item => item.Kind == LogFindingKind.NoAreas).ShouldEqual(warn);
    }

    [Theory]
    [InlineData("G1_11", true)]
    [InlineData("MapSpringMeadow", false)]
    void should_only_suspect_missing_levels_after_much_campaign_play(string code, bool warn)
    {
        for (var index = 0; index < 24; index++)
            Read(index, Header + $"Generating level 10 area \"{code}\" with seed 1");

        _reader.Check.Findings.Any(item => item.Kind == LogFindingKind.NoLevels).ShouldEqual(warn);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    void should_suspect_language_only_without_english_matches(bool hasEnglish, bool warn)
    {
        for (var index = 0; index < 6; index++)
            Read(index, Area);
        for (var index = 6; index < 22; index++)
            Read(index, Header + ": River hat jetzt Stufe 12 erreicht.");
        if (hasEnglish)
            Read(22, Header + ": River has been slain.");

        _reader.Check.Findings.Any(item => item.Kind == LogFindingKind.PossibleNonEnglish).ShouldEqual(warn);
        _reader.Check.Examples.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(2, 5, false)]
    [InlineData(3, 4, false)]
    [InlineData(3, 5, true)]
    void should_flag_a_previously_common_line_only_after_enough_finished_sessions(int earlier, int recent, bool warn)
    {
        for (var session = 0; session < earlier + recent + 1; session++)
        {
            Read(session * 60, Area);
            if (session < earlier)
            {
                Read(session * 60 + 1, Header + "[SCENE] Set Source [Hunting Grounds]");
                Read(session * 60 + 2, Header + ": River has been slain.");
                Read(session * 60 + 3, Header + ": River has received 10 to Spirit.");
            }
        }

        var findings = _reader.Check.Findings;
        findings.Contains(new LogFinding(LogFindingKind.MissingRecently, LogLineKind.AreaName, 5)).ShouldEqual(warn);
        findings.Any(item => item.Line is LogLineKind.Death or LogLineKind.Reward).ShouldBeFalse();
    }
}
