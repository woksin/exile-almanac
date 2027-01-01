using System.Reflection;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace ExileAlmanac.Mcp;

/// <summary>The one set of tools, for an outside assistant and for asking on the page.</summary>
static class AlmanacTools
{
    internal static object[] Groups(AlmanacQueries almanac) =>
        [new PlayTools(almanac), new DebriefTools(almanac), new MarketTools(almanac), new HistoryTools(almanac), new FarmTools(almanac), new WantedTools(almanac)];

    internal static IEnumerable<(object Group, MethodInfo Method, McpServerToolAttribute Tool)> In(IEnumerable<object> groups) =>
        from tools in groups
        from method in tools.GetType().GetMethods()
        let tool = method.GetCustomAttribute<McpServerToolAttribute>()
        where tool is not null
        select (tools, method, tool);

    /// <summary>The tools as functions a model can call. One that is not marked read only is left out.</summary>
    internal static IEnumerable<AIFunction> ReadOnly(IEnumerable<object> groups) =>
        In(groups).Where(found => found.Tool.ReadOnly)
            .Select(found => AIFunctionFactory.Create(found.Method, found.Group, new AIFunctionFactoryOptions { Name = found.Tool.Name }));
}
