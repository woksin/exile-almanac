using Cratis.Chronicle.Testing.EventSequences;
using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Saving;
using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Claiming;

namespace ExileAlmanac.Specs.Builds.Saving.for_SaveBuild;

public class when_the_code_is_that_of_the_version_before : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly string _code = PobExport.Code();
    static readonly string _other = PobExport.Code(PobExport.Xml.Replace("level=\"72\"", "level=\"73\""));
    readonly EventScenario _events = new();
    bool _same;
    bool _back;
    bool _stranger;
    bool _future;

    async Task Establish()
    {
        await _events.Given.ForEventSource(new CharacterName("Wayfarer")).Events(new CharacterClaimed());
        await _events.Given.ForEventSource(new BuildVersionId(Guid.NewGuid())).Events(Saved(_code, 0));
        await _events.Given.ForEventSource(new BuildVersionId(Guid.NewGuid())).Events(Saved(_other, 2));
    }

    async Task Because()
    {
        _same = await Accepts("Wayfarer", _at.AddDays(1));
        _back = await Accepts("Wayfarer", _at.AddDays(3));
        _stranger = await Accepts("Stranger", _at.AddDays(3));
        _future = await Accepts("Wayfarer", DateTimeOffset.MaxValue);
    }

    void Destroy() => _events.Dispose();

    [Fact] void should_refuse_the_same_code_again() => _same.ShouldBeFalse();
    [Fact] void should_accept_going_back_to_an_older_build() => _back.ShouldBeTrue();
    [Fact] void should_refuse_a_character_that_is_not_claimed() => _stranger.ShouldBeFalse();
    [Fact] void should_refuse_a_start_in_the_future() => _future.ShouldBeFalse();

    async Task<bool> Accepts(string character, DateTimeOffset from) =>
        (await new SaveBuild(Guid.NewGuid(), character, _code, string.Empty, from).Handle(null, _events.ReadModels, new Clock())).IsSuccess;

    static BuildSaved Saved(string code, int day) => new("Wayfarer", PobCode.Read(code).Build!, code, string.Empty, _at.AddDays(day), _at.AddDays(day));

    class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => _at.AddDays(10);
    }
}
