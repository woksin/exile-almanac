using ExileAlmanac.Specs.Recap;
using ExileAlmanac.Today.SinceLastHere;

namespace ExileAlmanac.Specs.Today.SinceLastHere.for_Briefing;

public class when_there_is_nothing_to_say : Specification
{
    BriefingLine[] _lines = [];

    void Because() => _lines = Briefing.Write(
        new([Play.Stay(Play.Map, Play.Noon(1), 10)], [], [], [], [], [], [], []), Play.Noon(2), "League", Play.Noon(3));

    [Fact] void should_have_no_lines() => _lines.ShouldBeEmpty();
}
