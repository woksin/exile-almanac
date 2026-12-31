using ExileAlmanac.Recap.Capsules.Opening;

namespace ExileAlmanac.Specs.Recap.Capsules.for_OpenCapsule;

public class when_opening : given.a_capsule
{
    bool _early;
    bool _onTime;
    bool _again;
    bool _unknown;

    async Task Because()
    {
        var opensAt = _sealedAt.AddDays(7);
        var command = new OpenCapsule(_id);
        _early = (await command.Handle(Capsule(Until(opensAt)), _events.ReadModels, new Clock(opensAt.AddSeconds(-1)))).IsSuccess;
        _onTime = (await command.Handle(Capsule(Until(opensAt)), _events.ReadModels, new Clock(opensAt))).IsSuccess;
        _again = (await command.Handle(Capsule(Until(opensAt), opensAt), _events.ReadModels, new Clock(opensAt.AddDays(1)))).IsSuccess;
        _unknown = (await command.Handle(null, _events.ReadModels, new Clock(opensAt))).IsSuccess;
    }

    [Fact] void should_refuse_before_its_time() => _early.ShouldBeFalse();
    [Fact] void should_open_when_its_time_has_come() => _onTime.ShouldBeTrue();
    [Fact] void should_refuse_a_second_time() => _again.ShouldBeFalse();
    [Fact] void should_refuse_a_capsule_that_does_not_exist() => _unknown.ShouldBeFalse();
}
