namespace ExileAlmanac.Specs.Ask.for_AskingModel;

public class when_the_model_asks_for_an_unknown_tool : given.a_model
{
    async Task Because()
    {
        _model = asked => asked == 1 ? Calls("delete_history") : Says("I cannot do that.");
        await Ask();
    }

    [Fact] void should_not_touch_the_almanac() => _toAlmanac.ShouldBeEmpty();
    [Fact] void should_let_the_model_answer() => _result.GetResult().Text.ShouldEqual("I cannot do that.");
    [Fact] void should_name_no_query() => _result.GetResult().LookUps.ShouldBeEmpty();
}
