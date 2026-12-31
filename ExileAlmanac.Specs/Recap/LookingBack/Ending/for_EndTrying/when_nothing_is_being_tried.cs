using ExileAlmanac.Recap.LookingBack;
using ExileAlmanac.Recap.LookingBack.Ending;
using ExileAlmanac.Recap.LookingBack.Listing;

namespace ExileAlmanac.Specs.Recap.LookingBack.Ending.for_EndTrying;

public class when_nothing_is_being_tried : Specification
{
    static readonly ChosenTry _running = new(Guid.NewGuid(), PlayMeasure.TownShare, "Sort less", Evenings.Day(1), null);

    [Fact] void should_refuse_an_unknown_try() => End(null).ShouldBeFalse();
    [Fact] void should_refuse_one_that_has_ended() => End(_running with { EndedAt = Evenings.Day(2) }).ShouldBeFalse();
    [Fact] void should_end_a_running_one() => End(_running).ShouldBeTrue();

    static bool End(ChosenTry? chosen) => new EndTrying(_running.Id).Handle(chosen, TimeProvider.System).IsSuccess;
}
