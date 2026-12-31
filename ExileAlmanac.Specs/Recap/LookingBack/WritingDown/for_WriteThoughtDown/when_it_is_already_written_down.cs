using ExileAlmanac.Recap.LookingBack;
using ExileAlmanac.Recap.LookingBack.Listing;
using ExileAlmanac.Recap.LookingBack.WritingDown;

namespace ExileAlmanac.Specs.Recap.LookingBack.WritingDown.for_WriteThoughtDown;

public class when_it_is_already_written_down : Specification
{
    static readonly Thought _thought = new(Guid.NewGuid(), PlayMeasure.TownShare, "Traded a lot", Evenings.Day(1));

    [Fact] void should_refuse_it() => Write(_thought).ShouldBeFalse();
    [Fact] void should_accept_a_new_one() => Write(null).ShouldBeTrue();

    static bool Write(Thought? thought) => new WriteThoughtDown(_thought.Id, PlayMeasure.TownShare, "Traded a lot").Handle(thought, TimeProvider.System).IsSuccess;
}
