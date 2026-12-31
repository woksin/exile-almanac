using System.Globalization;
using ModelContextProtocol;

namespace ExileAlmanac.Mcp;

/// <summary>Turns an ISO date or time into a moment. Without an offset it is the player's local time, and a date is its start.</summary>
static class SinceDate
{
    static readonly string[] _local = ["yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF"];
    static readonly string[] _zoned = ["yyyy-MM-dd'T'HH:mmK", "yyyy-MM-dd'T'HH:mm:ssK", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"];

    internal static DateTimeOffset Parse(string text, TimeZoneInfo zone)
    {
        var trimmed = text.Trim();
        if (DateTime.TryParseExact(trimmed, _local, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
            return new(local, zone.GetUtcOffset(local));
        if (DateTimeOffset.TryParseExact(trimmed, _zoned, CultureInfo.InvariantCulture, DateTimeStyles.None, out var zoned))
            return zoned;
        throw new McpException("Use an ISO date such as 2025-06-30, or a time such as 2025-06-30T18:00.");
    }
}
