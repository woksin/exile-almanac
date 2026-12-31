using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Cratis.Monads;
using ExileAlmanac.Ask.Answering;
using ExileAlmanac.Mcp;
using Microsoft.Extensions.Configuration;

namespace ExileAlmanac.Specs.Ask.for_AskingModel.given;

/// <summary>A model and an almanac that answer from memory, and remember what they were asked.</summary>
public class a_model : Specification
{
    internal const string Key = "not-a-real-key";
    internal readonly List<JsonObject> _toModel = [];
    internal readonly List<HttpRequestMessage> _toAlmanac = [];
    internal Func<int, HttpResponseMessage> _model = _ => Says("Hello.");
    internal string _rows = """[{"id":"5f0a8a52-6f0f-4c0e-9a53-0d5f3f6f0b11","maps":7}]""";
    internal Result<Answer, string> _result = null!;

    internal static HttpResponseMessage Says(string text) => Message(new() { ["role"] = "assistant", ["content"] = text }, "stop");

    internal static HttpResponseMessage Calls(string tool, string arguments = "{}", int times = 1) => Message(new()
    {
        ["role"] = "assistant",
        ["content"] = null,
        ["tool_calls"] = new JsonArray([.. Enumerable.Range(0, times).Select(number => new JsonObject
        {
            ["id"] = $"call_{number}",
            ["type"] = "function",
            ["function"] = new JsonObject { ["name"] = tool, ["arguments"] = arguments }
        })])
    }, "tool_calls");

    internal async Task Ask(params object[] more)
    {
        LoopbackAddress.TryParse(LoopbackAddress.Default, out var address);
        using var almanac = new AlmanacQueries(address!, new Responding(request =>
        {
            _toAlmanac.Add(request);
            return Json($$"""{"isSuccess":true,"data":{{_rows}}}""");
        }));
        var model = ChosenModel.In(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Ask:Endpoint"] = "http://localhost:11434/v1",
            ["Ask:Model"] = "small",
            ["Ask:Key"] = Key
        }).Build()).GetResult();
        var handler = new Responding(request =>
        {
            _toModel.Add(JsonNode.Parse(request.Content!.ReadAsStream())!.AsObject());
            return _model(_toModel.Count);
        });
        _result = await new AskingModel(model, TimeProvider.System, handler)
            .Ask("How did I do?", AlmanacTools.ReadOnly([.. AlmanacTools.Groups(almanac), .. more]), CancellationToken.None);
    }

    internal static string[] ToolsOffered(JsonObject request) =>
        [.. (request["tools"]?.AsArray() ?? []).Select(tool => tool!["function"]!["name"]!.GetValue<string>())];

    internal static string[] ToolResults(JsonObject request) =>
        [.. request["messages"]!.AsArray().Where(message => message!["role"]!.GetValue<string>() == "tool").Select(message => message!["content"]!.ToString())];

    static HttpResponseMessage Message(JsonObject message, string reason) => Json(new JsonObject
    {
        ["id"] = "1",
        ["object"] = "chat.completion",
        ["created"] = 1,
        ["model"] = "small",
        ["choices"] = new JsonArray(new JsonObject { ["index"] = 0, ["message"] = message, ["finish_reason"] = reason })
    }.ToJsonString());

    static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    sealed class Responding(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(respond(request));
    }
}
