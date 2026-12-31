using ExileAlmanac.Campaign.Levelling.Notes;
using ExileAlmanac.Campaign.Levelling.Removing;

namespace ExileAlmanac.Specs.Campaign.Levelling.for_RemoveAreaNote;

public class when_removing : Specification
{
    static readonly RemoveAreaNote _command = new("G1_1");

    [Fact] void should_remove_a_note_that_is_there() => _command.Handle(new AreaNote("G1_1", "Go left")).IsSuccess.ShouldBeTrue();
    [Fact] void should_refuse_when_there_is_none() => _command.Handle(null).IsSuccess.ShouldBeFalse();
}
