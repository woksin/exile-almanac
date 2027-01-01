using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;

namespace ExileAlmanac.Mcp;

/// <summary>Performs only the query routes the tools name, using the local Arc JSON contract.</summary>
sealed class AlmanacQueries(LoopbackAddress address, HttpMessageHandler? handler = null) : IDisposable
{
    readonly HttpClient _http = new(handler ?? address.CreateHandler())
    {
        BaseAddress = address.Origin,
        Timeout = TimeSpan.FromSeconds(10),
        MaxResponseContentBufferSize = 16 * 1024 * 1024
    };

    internal string Link(string path) => new Uri(address.Origin, path).AbsoluteUri;

    internal async Task<string> League(string? league, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(league))
            return league.Trim();
        var source = await Read(Query.PriceSource, cancellationToken);
        return source is JsonObject row ? row.Text("league") : string.Empty;
    }

    internal async Task<string> SelectedLeague(string? league, CancellationToken cancellationToken)
    {
        var selected = await League(league, cancellationToken);
        return selected.Length > 0 ? selected : throw new McpException("No price league is selected. Specify a league or choose one on the almanac's price board.");
    }

    internal Task<JsonObject[]> FirstRows(Query query, int limit, CancellationToken cancellationToken, params (string Name, string Value)[] arguments) =>
        Rows(query, cancellationToken, [.. arguments, ("pageSize", (CitedRows.Clamp(limit) + 1).ToString(CultureInfo.InvariantCulture))]);

    internal async Task<JsonObject[]> Rows(Query query, CancellationToken cancellationToken, params (string Name, string Value)[] arguments) =>
        (await Read(query, cancellationToken, arguments)).Objects();

    internal async Task<JsonNode?> One(Query query, CancellationToken cancellationToken, params (string Name, string Value)[] arguments) =>
        await Read(query, cancellationToken, arguments) is { } data ? data as JsonObject ?? data.Objects().FirstOrDefault() : null;

    // A JSON body keeps the player's copy out of the URL and can carry a full detailed item.
    internal async Task<JsonObject> ItemModifiers(string text, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/workbench/modifiers") { Content = JsonContent.Create(new { text }) };
        var result = await Send(request, cancellationToken);
        return result.Response as JsonObject ?? throw new McpException("The almanac did not return a modifier answer.");
    }

    async Task<JsonNode?> Read(Query query, CancellationToken cancellationToken, params (string Name, string Value)[] arguments)
    {
        var parameters = arguments.Where(argument => argument.Value.Length > 0)
            .Select(argument => $"{Uri.EscapeDataString(argument.Name)}={Uri.EscapeDataString(argument.Value)}");
        var path = $"{query.Path}?{string.Join('&', parameters.Prepend("waitForFirstResult=true&waitForFirstResultTimeout=8"))}";
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        return (await Send(request, cancellationToken)).Data;
    }

    async Task<ArcResult> Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new McpException($"The almanac refused its query (HTTP {(int)response.StatusCode}). Check that the running almanac matches this tool server.");
            var result = await response.Content.ReadFromJsonAsync<ArcResult>(cancellationToken);
            if (result is null || !result.IsSuccess)
                throw new McpException("The almanac could not answer its query. Check that it is ready and try again.");
            return result;
        }
        catch (HttpRequestException)
        {
            throw new McpException($"Could not read the almanac at {address.Origin}. Make sure it is running at that address and the query response is not too large.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new McpException($"The almanac at {address.Origin} did not respond in time. Make sure it is running and try again.");
        }
        catch (JsonException)
        {
            throw new McpException("The configured loopback address did not return an almanac query result. Check the almanac's address and version.");
        }
    }

    public void Dispose() => _http.Dispose();

    sealed record ArcResult(bool IsSuccess, JsonNode? Data, JsonNode? Response);
}

sealed record Query
{
    Query(string path) => Path = $"/api/{path}";

    internal string Path { get; }

    internal static readonly Query Sessions = new("journal/sessions/listing/all-sessions");
    internal static readonly Query SessionDebrief = new("journal/sessions/debrief/debrief-for-session");
    internal static readonly Query WeekDebrief = new("journal/sessions/debrief/debrief-for-week");
    internal static readonly Query Weeks = new("recap/weeks/all-weeks");
    internal static readonly Query Characters = new("journal/characters/listing/my-characters");
    internal static readonly Query Deaths = new("journal/deaths/listing/deadly-areas");
    internal static readonly Query Maps = new("atlas/runs/listing/all-runs");
    internal static readonly Query PriceSource = new("market/leagues/current-price-source");
    internal static readonly Query Prices = new("market/prices/listing/prices-in-league");
    internal static readonly Query PriceHistory = new("market/prices/listing/history-of-item");
    internal static readonly Query Worth = new("vault/worth/listing/worth-in-league");
    internal static readonly Query Hours = new("vault/hours/reading/hours-in-league");
    internal static readonly Query Sales = new("vault/sales/listing/sales-in-league");
    internal static readonly Query SavingsUnderway = new("vault/savings/measuring/progress-in-league");
    internal static readonly Query SavingsClosed = new("vault/savings/listing/closed-in-league");
    internal static readonly Query TreeByLog = new("builds/tree-from-log/tree-by-log");
    internal static readonly Query PatchChanges = new("builds/patch-changes/changes-to-version");
    internal static readonly Query FollowedBuild = new("builds/follow/progress/progress-of");
    internal static readonly Query BuildSteps = new("builds/comparing/steps-of-character");
    internal static readonly Query Gear = new("gear/worn/gear-of-my-characters");
    internal static readonly Query GearMix = new("gear/mixing/mix-for");
    internal static readonly Query Wishes = new("gear/wanted/listing/wishes");
    internal static readonly Query DropRates = new("atlas/drops/rates/rates-per-map");
    internal static readonly Query ModifierTolls = new("atlas/waystones/toll/toll-of-modifiers");
    internal static readonly Query Plans = new("journal/plans/listing/all-plans");
    internal static readonly Query Crafts = new("workbench/crafts/listing/crafts-in-league");
    internal static readonly Query CraftPlans = new("workbench/crafts/plans/plans-in-league");
    internal static readonly Query BusyItems = new("market/exchange/busiest/busiest-items");
    internal static readonly Query Loops = new("market/exchange/looping/loops-above-one");
    internal static readonly Query ItemTrade = new("market/exchange/trading/trade-of-item");
    internal static readonly Query MapPace = new("atlas/bests/pace/pace-per-map");
    internal static readonly Query Rewards = new("campaign/rewards/checking/my-reward-checklists");
    internal static readonly Query Splits = new("campaign/splits/splits-per-character");
    internal static readonly Query SinceLastHere = new("today/since-last-here/since-last-here");
    internal static readonly Query Story = new("recap/story/story-of-league");
    internal static readonly Query TwoStarts = new("recap/then-and-now/side-by-side");
}
