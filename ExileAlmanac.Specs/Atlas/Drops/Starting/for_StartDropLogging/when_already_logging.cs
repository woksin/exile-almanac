using ExileAlmanac.Atlas.Drops.Starting;
using ExileAlmanac.Specs.Atlas.Drops.for_DropBook;

namespace ExileAlmanac.Specs.Atlas.Drops.Starting.for_StartDropLogging;

public class when_already_logging : Specification
{
    [Fact] void should_refuse_it() => new StartDropLogging("Orbs").Handle(TestMaps.Log(0), TimeProvider.System).IsSuccess.ShouldBeFalse();
    [Fact] void should_allow_it_after_a_stop() => new StartDropLogging("Orbs").Handle(TestMaps.Log(0, 1), TimeProvider.System).IsSuccess.ShouldBeTrue();
}
