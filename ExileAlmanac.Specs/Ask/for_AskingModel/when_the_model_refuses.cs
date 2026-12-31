using System.Net;

namespace ExileAlmanac.Specs.Ask.for_AskingModel;

public class when_the_model_refuses : given.a_model
{
    async Task Because()
    {
        _model = _ => new(HttpStatusCode.Unauthorized) { Content = new StringContent($"Wrong key: {Key}") };
        await Ask();
    }

    [Fact] void should_have_no_answer() => _result.TryGetError(out _).ShouldBeTrue();
    [Fact] void should_not_repeat_the_key() => (_result.TryGetError(out var problem) ? problem : Key).ShouldNotContain(Key);
    [Fact] void should_not_ask_again() => _toModel.Count.ShouldEqual(1);
}
