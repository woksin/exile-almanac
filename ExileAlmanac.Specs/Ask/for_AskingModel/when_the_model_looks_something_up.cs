using ExileAlmanac.Ask.Answering;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Specs.Ask.for_AskingModel;

public class when_the_model_looks_something_up : given.a_model
{
    sealed class Writing
    {
        [McpServerTool(Name = "forget_everything")]
        public string Forget() => "Gone.";
    }

    async Task Because()
    {
        _model = asked => asked == 1 ? Calls("recent_sessions", """{"limit":3}""") : Says("You ran 7 maps.");
        await Ask(new Writing());
    }

    [Fact] void should_answer_in_the_models_words() => _result.GetResult().Text.ShouldEqual("You ran 7 maps.");
    [Fact] void should_name_the_query_and_its_page() => _result.GetResult().LookUps.ShouldContainOnly(new LookUp("recent_sessions", "/sessions"));
    [Fact] void should_give_the_model_the_figures() => ToolResults(_toModel[1]).Single().ShouldContain("\"maps\":7");
    [Fact] void should_only_read_the_almanac() => _toAlmanac.All(request => request.Method == HttpMethod.Get).ShouldBeTrue();
    [Fact] void should_offer_the_read_only_queries() => ToolsOffered(_toModel[0]).ShouldContain("recent_sessions");
    [Fact] void should_not_offer_a_tool_that_can_change_something() => ToolsOffered(_toModel[0]).ShouldNotContain("forget_everything");
}
