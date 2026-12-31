using ExileAlmanac.Ask.Answering;

namespace ExileAlmanac.Specs.Ask.for_AskingModel;

public class when_the_model_asks_for_too_much_at_once : given.a_model
{
    async Task Because()
    {
        _model = asked => asked == 1 ? Calls("recent_sessions", times: 50) : Says("Enough.");
        await Ask();
    }

    [Fact] void should_only_run_the_queries_one_question_may_use() => _toAlmanac.Count.ShouldEqual(LookUps.MostQueries);
}
