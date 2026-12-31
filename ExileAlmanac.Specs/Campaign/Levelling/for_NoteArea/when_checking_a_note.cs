using ExileAlmanac.Campaign.Levelling.Noting;

namespace ExileAlmanac.Specs.Campaign.Levelling.for_NoteArea;

public class when_checking_a_note : Specification
{
    static bool Accepts(string area, string note) => new NoteAreaValidator().Validate(new NoteArea(area, note)).IsValid;

    [Fact] void should_accept_a_note_on_a_known_area() => Accepts("G1_1", "Go left").ShouldBeTrue();
    [Fact] void should_refuse_an_unknown_area() => Accepts("Nowhere", "Go left").ShouldBeFalse();
    [Fact] void should_refuse_an_empty_note() => Accepts("G1_1", "  ").ShouldBeFalse();
    [Fact] void should_refuse_a_note_that_is_too_long() => Accepts("G1_1", new string('a', 501)).ShouldBeFalse();
}
