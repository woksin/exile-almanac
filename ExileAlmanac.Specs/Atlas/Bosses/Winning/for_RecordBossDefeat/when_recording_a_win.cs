using ExileAlmanac.Atlas.Bosses.Winning;

namespace ExileAlmanac.Specs.Atlas.Bosses.Winning.for_RecordBossDefeat;

public class when_recording_a_win : Specification
{
    static readonly RecordBossDefeat _command = new("MapUberBoss_Monolith:7", " Stayed close ");

    [Fact] void should_accept_the_first() => _command.Handle(null, TimeProvider.System).GetResult().Note.ShouldEqual("Stayed close");
    [Fact] void should_accept_it_again_after_a_mistake() => _command.Handle(new("MapUberBoss_Monolith:7", false, string.Empty), TimeProvider.System).IsSuccess.ShouldBeTrue();
    [Fact] void should_refuse_a_second() => _command.Handle(new("MapUberBoss_Monolith:7", true, string.Empty), TimeProvider.System).IsSuccess.ShouldBeFalse();
    [Fact] void should_refuse_an_area_that_is_no_arena() => new RecordBossDefeatValidator().Validate(new RecordBossDefeat("MapCreek:7", string.Empty)).IsValid.ShouldBeFalse();
}
