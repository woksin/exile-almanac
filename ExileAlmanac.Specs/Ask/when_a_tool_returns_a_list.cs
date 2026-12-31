using System.Net;
using ExileAlmanac.Mcp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;

namespace ExileAlmanac.Specs.Ask;

public class when_a_tool_returns_a_list
{
    const string SessionQuery = "/api/journal/sessions/listing/all-sessions";

    [Theory]
    [InlineData(null, 37, 20, true)]
    [InlineData(1000, 137, 100, true)]
    [InlineData(20, 20, 20, false)]
    [InlineData(20, 3, 3, false)]
    [InlineData(20, 0, 0, false)]
    public async Task should_cap_citable_rows_and_indicate_truncation(int? requested, int matches, int returned, bool truncated)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var ids = Enumerable.Range(0, matches).Select(_ => Guid.NewGuid()).ToArray();
        await using var app = Host();
        app.MapGet(SessionQuery, (int pageSize) => Results.Json(new { isSuccess = true, data = ids.Take(pageSize).Select(id => new { id, maps = 1 }) }));
        await app.StartAsync(deadline.Token);
        using var almanac = Connect(app);
        var tools = new PlayTools(almanac);

        var result = requested is null
            ? await tools.RecentSessions(cancellationToken: deadline.Token)
            : await tools.RecentSessions(requested.Value, deadline.Token);

        result["truncated"]!.GetValue<bool>().ShouldEqual(truncated);
        var origin = LoopbackOrigin(app);
        result["rows"]!.AsArray().Select(row => row!["link"]!.GetValue<string>()).ShouldEqual(ids.Take(returned).Select(id => $"{origin}/sessions/{id}"));
    }

    [Fact]
    public async Task should_not_follow_a_redirect_from_an_allowlisted_query()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var app = Host();
        app.MapGet(SessionQuery, () => Results.Redirect("/different-route"));
        app.MapGet("/different-route", () => Results.Json(new { isSuccess = true, data = Array.Empty<int>() }));
        await app.StartAsync(deadline.Token);
        using var almanac = Connect(app);

        await Assert.ThrowsAsync<McpException>(() => new PlayTools(almanac).RecentSessions(cancellationToken: deadline.Token));
    }

    static WebApplication Host()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        return builder.Build();
    }

    static string LoopbackOrigin(WebApplication app) => $"http://localhost:{new Uri(app.Urls.Single()).Port}";

    static AlmanacQueries Connect(WebApplication app)
    {
        Assert.True(LoopbackAddress.TryParse(LoopbackOrigin(app), out var address));
        // Exercise localhost's IPv4 fallback without DNS: Kestrel only listens on IPv4 in this fixture.
        return new AlmanacQueries(address!);
    }
}
