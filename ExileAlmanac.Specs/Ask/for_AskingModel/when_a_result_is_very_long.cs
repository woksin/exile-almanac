using System.Text.Json;
using ExileAlmanac.Ask.Answering;

namespace ExileAlmanac.Specs.Ask.for_AskingModel;

public class when_a_result_is_very_long : given.a_model
{
    async Task Because()
    {
        _rows = JsonSerializer.Serialize(new[] { new { id = new string('x', 100_000), maps = 1 } });
        _model = asked => asked == 1 ? Calls("recent_sessions", times: 10) : Says("Enough.");
        await Ask();
    }

    [Fact] void should_cut_each_result() => ToolResults(_toModel[1]).All(result => result.Length < LookUps.LongestResult + 200).ShouldBeTrue();
    [Fact] void should_cut_them_all_together() => ToolResults(_toModel[1]).Sum(result => result.Length).ShouldBeLessThan(LookUps.LongestInAll + 2000);
}
