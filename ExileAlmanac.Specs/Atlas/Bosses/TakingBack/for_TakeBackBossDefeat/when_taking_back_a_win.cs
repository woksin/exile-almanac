using ExileAlmanac.Atlas.Bosses.TakingBack;

namespace ExileAlmanac.Specs.Atlas.Bosses.TakingBack.for_TakeBackBossDefeat;

public class when_taking_back_a_win : Specification
{
    static readonly TakeBackBossDefeat _command = new("MapUberBoss_Monolith:7");

    [Fact] void should_accept_a_recorded_win() => _command.Handle(new("MapUberBoss_Monolith:7", true, string.Empty), TimeProvider.System).IsSuccess.ShouldBeTrue();
    [Fact] void should_refuse_without_one() => _command.Handle(null, TimeProvider.System).IsSuccess.ShouldBeFalse();
}
