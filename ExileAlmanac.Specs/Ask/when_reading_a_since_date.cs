using ExileAlmanac.Mcp;
using ModelContextProtocol;

namespace ExileAlmanac.Specs.Ask;

public class when_reading_a_since_date
{
    static readonly TimeZoneInfo _zone = TimeZoneInfo.CreateCustomTimeZone("two-ahead", TimeSpan.FromHours(2), "two-ahead", "two-ahead");

    [Theory]
    [InlineData("2025-06-30", "2025-06-29T22:00:00Z")]
    [InlineData("2025-06-30T18:30", "2025-06-30T16:30:00Z")]
    [InlineData("2025-06-30T18:30:00Z", "2025-06-30T18:30:00Z")]
    [InlineData("2025-06-30T18:30:00-05:00", "2025-06-30T23:30:00Z")]
    public void should_read_it_as_local_unless_it_says_otherwise(string text, string moment) =>
        SinceDate.Parse(text, _zone).UtcDateTime.ShouldEqual(DateTimeOffset.Parse(moment, System.Globalization.CultureInfo.InvariantCulture).UtcDateTime);

    [Theory]
    [InlineData("last Monday")]
    [InlineData("30/06/2025")]
    public void should_refuse_what_is_not_an_iso_date(string text) => Assert.Throws<McpException>(() => SinceDate.Parse(text, _zone));
}
