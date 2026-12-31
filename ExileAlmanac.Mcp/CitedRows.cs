using System.Globalization;
using System.Text.Json.Nodes;

namespace ExileAlmanac.Mcp;

/// <summary>Prepares structured, bounded results without pasting untrusted text into tool instructions.</summary>
static class CitedRows
{
    internal const int DefaultLimit = 20;
    const int MaxLimit = 100;

    internal static int Clamp(int requested) => Math.Clamp(requested, 1, MaxLimit);

    internal static JsonObject Page<T>(string link, IEnumerable<T> matches, int limit, Func<T, JsonObject> cite)
    {
        var applied = Clamp(limit);
        var window = matches.Take(applied + 1).ToArray();
        return new()
        {
            ["link"] = link,
            ["limit"] = applied,
            ["truncated"] = window.Length > applied,
            ["rows"] = new JsonArray([.. window.Take(applied).Select(cite)])
        };
    }

    internal static JsonObject Cite(this JsonObject row, string link, params string[] fields)
    {
        var cited = new JsonObject { ["link"] = link };
        foreach (var field in fields)
            if (row.TryGetPropertyValue(field, out var value))
                cited[field] = value?.DeepClone();
        return cited;
    }

    internal static JsonObject[] Objects(this JsonNode? array) => array is JsonArray rows ? [.. rows.OfType<JsonObject>()] : [];

    internal static string Text(this JsonObject row, string field) => row[field] is JsonValue value && value.TryGetValue<string>(out var text) ? text : string.Empty;

    internal static int Number(this JsonObject row, string field) => row[field] is JsonValue value && value.TryGetValue<int>(out var number) ? number : 0;

    internal static DateTimeOffset Time(this JsonObject row, string field) =>
        DateTimeOffset.TryParse(row.Text(field), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at) ? at : DateTimeOffset.MinValue;

    internal static bool Matches(this JsonObject row, string field, string? filter) => string.IsNullOrWhiteSpace(filter) ||
        row.Text(field).Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase);
}
