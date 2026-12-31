using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExileAlmanac.Market.Prices.Collecting;

/// <summary>What one pair of items did on the currency exchange in one hour.</summary>
/// <param name="First">One item of the pair.</param>
/// <param name="Second">The other item.</param>
/// <param name="FirstTraded">How many of the first changed hands.</param>
/// <param name="SecondTraded">How many of the second changed hands.</param>
/// <param name="FirstStock">The most of the first that was on offer.</param>
/// <param name="SecondStock">The most of the second that was on offer.</param>
/// <param name="LowestRate">The fewest of the second paid for one of the first, or 0 without trade.</param>
/// <param name="HighestRate">The most of the second paid for one of the first, or 0 without trade.</param>
public record ExchangePair(
    string First, string Second, double FirstTraded, double SecondTraded, double FirstStock, double SecondStock, double LowestRate, double HighestRate);

/// <summary>One finished hour on the currency exchange, for one league.</summary>
/// <param name="At">When the hour ended.</param>
/// <param name="Pairs">Every pair that was on offer.</param>
public record ExchangeHour(DateTimeOffset At, ExchangePair[] Pairs);

/// <summary>One finished hour, for every league.</summary>
/// <param name="At">When the hour ended.</param>
/// <param name="Leagues">The hour per league, the busiest league first.</param>
public record ExchangeHours(DateTimeOffset At, IReadOnlyDictionary<string, ExchangeHour> Leagues);

/// <summary>
/// Reads the currency exchange history that Grinding Gear Games publishes for everyone: one file per finished hour,
/// without sign-in, which never changes once it is there.
/// </summary>
/// <param name="http">The client, with its base address and User-Agent set.</param>
public class ExchangeFeed(HttpClient http)
{
    /// <summary>Gives the start of the hour a moment is in.</summary>
    /// <param name="at">The moment.</param>
    /// <returns>The start of its hour.</returns>
    public static DateTimeOffset HourOf(DateTimeOffset at) => DateTimeOffset.FromUnixTimeSeconds(at.ToUnixTimeSeconds() / 3600 * 3600);

    /// <summary>Reads one hour.</summary>
    /// <param name="start">When the hour started.</param>
    /// <param name="cancellationToken">Stops the work.</param>
    /// <returns>The hour, or null when it is not published.</returns>
    public async Task<ExchangeHours?> Read(DateTimeOffset start, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(
            start.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            return null;
        response.EnsureSuccessStatusCode();
        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return From(await JsonSerializer.DeserializeAsync<Published>(body, cancellationToken: cancellationToken), start);
    }

    internal static ExchangeHours? From(Published? published, DateTimeOffset start)
    {
        if (published?.Markets is not { Length: > 0 } markets)
            return null;

        var ended = start.AddHours(1);
        return new(ended, markets
            .Where(market => market.League.Length > 0 && market.Pair.Length == 2)
            .GroupBy(market => market.League)
            .OrderByDescending(league => league.Count())
            .ToDictionary(league => league.Key, league => new ExchangeHour(ended, [.. league.Select(From)])));
    }

    static ExchangePair From(PublishedMarket market)
    {
        var (first, second) = (market.Pair[0], market.Pair[1]);
        double[] rates = [.. new[] { market.LowestRatio, market.HighestRatio }
            .Where(ratio => ratio.GetValueOrDefault(first) > 0 && ratio.GetValueOrDefault(second) > 0)
            .Select(ratio => ratio[second] / ratio[first])];
        return new(
            Goods.IdOf(first), Goods.IdOf(second), market.Traded.GetValueOrDefault(first), market.Traded.GetValueOrDefault(second),
            market.HighestStock.GetValueOrDefault(first), market.HighestStock.GetValueOrDefault(second), rates.DefaultIfEmpty().Min(), rates.DefaultIfEmpty().Max());
    }

    internal record Published([property: JsonPropertyName("markets")] PublishedMarket[]? Markets);

    internal record PublishedMarket
    {
        [JsonPropertyName("league")] public string League { get; init; } = string.Empty;
        [JsonPropertyName("market_pair")] public string[] Pair { get; init; } = [];
        [JsonPropertyName("volume_traded")] public Dictionary<string, double> Traded { get; init; } = [];
        [JsonPropertyName("highest_stock")] public Dictionary<string, double> HighestStock { get; init; } = [];
        [JsonPropertyName("lowest_ratio")] public Dictionary<string, double> LowestRatio { get; init; } = [];
        [JsonPropertyName("highest_ratio")] public Dictionary<string, double> HighestRatio { get; init; } = [];
    }
}
