using System.Text;
using System.Text.Json;
using ExileAlmanac.Keeping.Restoring;
using ExileAlmanac.Market.Leagues;

namespace ExileAlmanac.Specs.Keeping.Restoring.for_ReadingExport;

public class when_checking_a_file : Specification
{
    const string Header = """{"format":"exile-almanac","version":1,"exportedAt":"2026-03-10T11:00:00Z"}""";
    const string Event = """{"sequence":0,"type":"league-chosen","generation":1,"source":"league","recordedAt":"2026-03-10T11:00:00Z","content":{"league":"Standard"}}""";
    const string Footer = """{"events":1}""";
    static readonly Dictionary<(string Id, uint Generation), Type> _types = new() { [("league-chosen", 1)] = typeof(LeagueChosen) };
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    [Fact]
    async Task should_accept_a_complete_file_without_a_final_newline()
    {
        using var file = new MemoryStream(Encoding.UTF8.GetBytes($"{Header}\r\n{Event}\r\n{Footer}"));
        (await ReadingExport.Read(file, _types, _json)).GetResult().Preview.ToRestore.ShouldEqual(1);
    }

    [Theory]
    [InlineData(Header + "\n" + Event, RestoreRefusal.Incomplete)]
    [InlineData(Header + "\n" + Footer, RestoreRefusal.Incomplete)]
    [InlineData("""{"format":"exile-almanac","version":99,"exportedAt":"2026-03-10T11:00:00Z"}""" + "\n" + Footer, RestoreRefusal.UnknownVersion)]
    [InlineData(Header + "\n" + """{"sequence":0,"type":"made-up","generation":1,"source":"league","recordedAt":"2026-03-10T11:00:00Z","content":{}}""" + "\n" + Footer, RestoreRefusal.UnknownType)]
    [InlineData(Header + "\n" + """{"sequence":0,"type":"league-chosen","generation":1,"source":"league","recordedAt":"2026-03-10T11:00:00Z","content":{}}""" + "\n" + Footer, RestoreRefusal.Malformed)]
    [InlineData(Header + "\n" + Event + "\n" + Footer + "\n" + Event, RestoreRefusal.Malformed)]
    async Task should_refuse_a_file_that_cannot_be_restored_whole(string text, RestoreRefusal kind)
    {
        using var file = new MemoryStream(Encoding.UTF8.GetBytes(text));
        (await ReadingExport.Read(file, _types, _json)).GetError().Kind.ShouldEqual(kind);
    }
    [Fact]
    async Task should_refuse_an_overlong_line_before_reading_the_rest_of_the_file()
    {
        using var file = new MemoryStream(Encoding.UTF8.GetBytes($"{Header}\n{new string(' ', 3 * 1024 * 1024)}"));
        (await ReadingExport.Read(file, _types, _json)).GetError().Kind.ShouldEqual(RestoreRefusal.TooLarge);
    }
}
