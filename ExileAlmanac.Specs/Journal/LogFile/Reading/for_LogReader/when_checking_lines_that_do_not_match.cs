using System.Text.Json;
using ExileAlmanac.Journal.LogFile.Reading;

namespace ExileAlmanac.Specs.Journal.LogFile.Reading.for_LogReader;

public class when_checking_lines_that_do_not_match : Specification
{
    const string Header = "2026/01/02 19:00:01 123 123abc [INFO Client 987] ";
    const string Area = "Generating level 10 area \"G1_11\" with seed 1";
    readonly LogReader _reader = new(TimeZoneInfo.Utc);

    [Theory]
    [InlineData(": HiddenChar (HiddenClass) is now level 12 from HiddenAccount", "Name", "12")]
    [InlineData("Generating level 10 area \"PrivateArea\" seed changed 1 /Users/hiddenUser", "10", "1")]
    [InlineData("[SCENE] Set Source [PrivateArea] from C:\\HiddenFolder", "[SCENE]", "Source")]
    [InlineData(": You have received 10 for HiddenAccount from 10.11.12.13", "You", "10")]
    void should_only_expose_redacted_examples(string line, string firstAllowed, string secondAllowed)
    {
        _reader.Read(Header + line);

        _reader.Check.Findings.Select(item => item.Kind).Single().ShouldEqual(LogFindingKind.NearMisses);
        var example = _reader.Check.Examples.Single();
        example.Contains(firstAllowed, StringComparison.Ordinal).ShouldBeTrue();
        example.Contains(secondAllowed, StringComparison.Ordinal).ShouldBeTrue();
        var report = JsonSerializer.Serialize(_reader.Check);
        foreach (var hidden in new[] { "Hidden", "PrivateArea", "hiddenUser", "10.11.12.13", "123abc" })
            report.Contains(hidden, StringComparison.Ordinal).ShouldBeFalse();
    }

    [Theory]
    [InlineData(": @From HiddenChar: is now level wrong")]
    [InlineData("@To HiddenChar: Generating level something else")]
    [InlineData(": #HiddenChar: has been slain maybe")]
    [InlineData("$HiddenChar: has been slain maybe")]
    [InlineData("%HiddenChar: has been slain maybe")]
    [InlineData("&HiddenChar: has been slain maybe")]
    [InlineData(": HiddenChar: is now level wrong")]
    [InlineData("Connecting to instance server at 10.11.12.13:1234")]
    [InlineData("Account login for HiddenAccount")]
    void should_never_use_unrelated_lines_as_evidence(string line)
    {
        for (var index = 0; index < 5; index++)
            _reader.Read(Header + Area);
        for (var index = 0; index < 20; index++)
            _reader.Read(Header + line);

        _reader.Check.Findings.ShouldBeEmpty();
        _reader.Check.Examples.ShouldBeEmpty();
    }

    [Fact]
    void should_not_keep_unlimited_examples()
    {
        for (var index = 0; index < 10; index++)
            _reader.Read(Header + $"Generating level {index} area \"G1_11\" seed changed 1");

        _reader.Check.Examples.Length.ShouldEqual(5);
    }

    [Fact]
    void should_ignore_game_like_text_from_other_sources()
    {
        _reader.Read("2026/01/02 19:00:01 [INFO HiddenAccount 1] Generating level 10 area HiddenArea");

        _reader.Check.Examples.ShouldBeEmpty();
        _reader.Check.Findings.ShouldBeEmpty();
    }
}
