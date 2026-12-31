using ExileAlmanac.Ask.Answering;

namespace ExileAlmanac.Specs.Ask.for_AskingModel;

public class when_the_model_never_stops_looking : given.a_model
{
    async Task Because()
    {
        _model = _ => ToolsOffered(_toModel[^1]).Length > 0 ? Calls("recent_sessions") : Says("That is what I have.");
        await Ask();
    }

    [Fact] void should_stop_after_the_last_round() => _toAlmanac.Count.ShouldEqual(AskingModel.MostRounds);
    [Fact] void should_ask_once_more_for_the_answer() => _toModel.Count.ShouldEqual(AskingModel.MostRounds + 1);
    [Fact] void should_say_it_was_stopped() => _result.GetResult().Stopped.ShouldBeTrue();
}
