using System.Text.Json;
using Cratis.Chronicle.Testing.EventSequences;
using ExileAlmanac.Keeping.Exporting;
using ExileAlmanac.Market.Leagues;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Recap.Capsules;
using ExileAlmanac.Recap.Capsules.Opening;
using ExileAlmanac.Recap.Capsules.Sealing;
using ExileAlmanac.Vault.Worth.Counting;

namespace ExileAlmanac.Specs.Keeping.Exporting.for_AlmanacExport;

public class when_exporting_more_than_a_page : Specification
{
    const int Leagues = 450;
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    readonly EventScenario _events = new();
    readonly CapsuleId _capsule = Guid.NewGuid();
    readonly List<JsonElement> _lines = [];

    async Task Establish()
    {
        await _events.EventLog.Append(_capsule, new CapsuleSealed("Two\nlines", new(CapsuleKey.Date, _at, string.Empty, 0, "League", string.Empty, string.Empty, PriceDirection.Unknown, 0), _at));
        for (var number = 0; number < Leagues; number++)
            await _events.EventLog.Append(LeagueChoiceId.ThisMachine, new LeagueChosen($"League {number}"));
        await _events.EventLog.Append("League", new VaultCounted([new("orb", "Orb", 3, 2.5)], _at));
        await _events.EventLog.Append(_capsule, new CapsuleOpened(_at));
    }

    async Task Because()
    {
        await foreach (var line in AlmanacExport.Lines(_events.EventLog, new(JsonSerializerDefaults.Web) { WriteIndented = true }, _at))
        {
            using var document = JsonDocument.Parse(line);
            line.ShouldNotContain("\n");
            _lines.Add(document.RootElement.Clone());
        }
    }

    void Destroy() => _events.Dispose();

    [Fact] void should_begin_with_the_format_and_version() => (_lines[0].GetProperty("format").GetString(), _lines[0].GetProperty("version").GetInt32()).ShouldEqual((AlmanacExport.Format, AlmanacExport.Version));
    [Fact] void should_hold_every_event_once_in_order() => _lines[1..^1].Select(line => line.GetProperty("sequence").GetInt32()).ShouldEqual(Enumerable.Range(0, Leagues + 3));
    [Fact] void should_name_every_type_as_often_as_it_happened() => _lines[1..^1].CountBy(line => line.GetProperty("type").GetString()).ToDictionary().ShouldEqual(
        new Dictionary<string, int> { ["capsule-sealed"] = 1, ["league-chosen"] = Leagues, ["vault-counted"] = 1, ["capsule-opened"] = 1 });
    [Fact] void should_keep_what_the_player_wrote() => _lines[1].GetProperty("content").GetProperty("note").GetString().ShouldEqual("Two\nlines");
    [Fact] void should_keep_lists_inside_an_event() => _lines[^3].GetProperty("content").GetProperty("items")[0].GetProperty("divineEach").GetDouble().ShouldEqual(2.5);
    [Fact] void should_say_what_an_event_is_about() => _lines[1].GetProperty("source").GetString().ShouldEqual(_capsule.Value.ToString());
    [Fact] void should_end_with_the_number_of_events() => _lines[^1].GetProperty("events").GetInt32().ShouldEqual(Leagues + 3);
}
