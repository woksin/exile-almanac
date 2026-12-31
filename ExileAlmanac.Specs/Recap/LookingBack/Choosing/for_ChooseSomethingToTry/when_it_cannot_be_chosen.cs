using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Recap.LookingBack;
using ExileAlmanac.Recap.LookingBack.Choosing;

namespace ExileAlmanac.Specs.Recap.LookingBack.Choosing.for_ChooseSomethingToTry;

public class when_it_cannot_be_chosen : Specification
{
    [Fact] Task should_refuse_the_same_try_twice() => Refuses(PlayMeasure.TownShare, "Sort less", new SomethingToTryChosen(PlayMeasure.TownShare, "Sort less", Evenings.Day(1)));
    [Fact] Task should_refuse_it_without_words() => Refuses(PlayMeasure.TownShare, " ");
    [Fact] Task should_refuse_it_without_a_number_to_follow() => Refuses(PlayMeasure.Unknown, "Sort less");

    static async Task Refuses(PlayMeasure about, string text, params object[] events)
    {
        TryId id = Guid.NewGuid();
        using var scenario = new CommandScenario<ChooseSomethingToTry>();
        scenario.Given.ForEventSource(id).Events(events);
        var result = await scenario.Execute(new(id, about, text));
        result.IsSuccess.ShouldBeFalse();
        result.ValidationResults.ShouldNotBeEmpty();
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
