using System.Text.Json.Nodes;
using ExileAlmanac.Mcp;

namespace ExileAlmanac.Specs.Ask;

public class when_a_tool_returns_a_list
{
    const string Link = "http://localhost:5210/sessions";

    [Theory]
    [InlineData(CitedRows.DefaultLimit, 37, 20, true)]
    [InlineData(1000, 137, 100, true)]
    [InlineData(20, 20, 20, false)]
    [InlineData(20, 3, 3, false)]
    [InlineData(20, 0, 0, false)]
    public void should_cap_citable_rows_and_indicate_truncation(int requested, int matches, int returned, bool truncated)
    {
        var result = CitedRows.Page(Link, Enumerable.Range(0, matches), requested, id => new JsonObject { ["id"] = id, ["link"] = $"{Link}/{id}" });

        result["truncated"]!.GetValue<bool>().ShouldEqual(truncated);
        result["rows"]!.AsArray().Select(row => row!["link"]!.GetValue<string>()).ShouldEqual(Enumerable.Range(0, returned).Select(id => $"{Link}/{id}"));
    }
}
