using System.Text;
using System.Text.Json;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Monads;
using ExileAlmanac.Campaign.Rewards.Taking;
using ExileAlmanac.Campaign.Rewards.TakingBack;
using ExileAlmanac.Journal.LogFile.Choosing;
using ExileAlmanac.Keeping.Exporting;
using ExileAlmanac.Keeping.Restoring;
using ExileAlmanac.Market.Leagues;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Market.Watches.Listing;
using ExileAlmanac.Market.Watches.Reaching;
using ExileAlmanac.Market.Watches.Setting;
using ExileAlmanac.Recap.Capsules.Sealing;

namespace ExileAlmanac.Specs.Keeping.Restoring.for_RestoreAlmanac;

public class when_reading_and_restoring_an_export : Specification
{
    static readonly DateTimeOffset _first = new(2026, 3, 10, 11, 0, 0, TimeSpan.Zero);
    static readonly DateTimeOffset _last = _first.AddHours(1);
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    static readonly PricesMoved _prices = new("Standard", "Currency", [], _first);

    [Fact]
    async Task should_keep_player_history_in_order_without_adding_the_feed_again()
    {
        using var original = new EventScenario();
        await original.EventLog.AppendMany(new EventForEventSourceId[]
        {
            new("league-choice", new LeagueChosen("Standard")) { Occurred = _last },
            new("prices", _prices) { Occurred = _first },
            new("file-choice", new LogFileChosen("/game/Client.txt")) { Occurred = _first }
        });
        var lines = new StringBuilder();
        await foreach (var line in AlmanacExport.Lines(original.EventLog, _json, _last))
            lines.AppendLine(line);

        using var target = new EventScenario();
        await target.EventLog.Append("local-prices", _prices);
        var restore = new RestoreAlmanac(target.EventLog, Defaults.Instance.EventTypes, TimeProvider.System);
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(lines.ToString()));
        var file = (await ReadingExport.Read(input, restore.KnownTypes, _json)).GetResult();

        file.Preview.Complete.ShouldBeTrue();
        file.Preview.Version.ShouldEqual(1);
        file.Preview.ExportedAt.ShouldEqual(_last);
        file.Preview.First.ShouldEqual(_first);
        file.Preview.Last.ShouldEqual(_last);
        file.Preview.Kinds.Single(kind => kind.Skipped).ShouldEqual(new ExportKind("prices-moved", 1, true));
        (await target.EventLog.GetLatest(10)).Events.Count().ShouldEqual(1);

        (await restore.IsNew(CancellationToken.None)).ShouldBeTrue();
        var result = await restore.Restore(file, CancellationToken.None);
        if (result.TryGetError(out var error))
            throw new InvalidOperationException($"The checked player history was refused: {error.Kind}.");
        result.GetResult().ShouldEqual(2);
        var restored = (await target.EventLog.GetPage(EventSequencePageRequest.Forward(null, 10))).Events.ToArray();
        restored.Select(entry => entry.Context.EventSourceId.Value).ShouldEqual(new[] { "local-prices", "league-choice", "file-choice" });
        restored.Skip(1).Select(entry => entry.Context.Occurred).ShouldEqual(new[] { _last, _first });
        JsonSerializer.SerializeToElement(restored[1].Content, _json).GetProperty("league").GetString().ShouldEqual("Standard");
        RestoredHistory.Contains(restored[2].Context).ShouldBeTrue();
        ChosenLogFile.Reduce(new LogFileChosen("/game/Client.txt"), null, restored[2].Context).Path.ShouldEqual(string.Empty);

        (await restore.Restore(file, CancellationToken.None)).GetError().Kind.ShouldEqual(RestoreRefusal.NotNew);
        (await target.EventLog.GetLatest(10)).Events.Count().ShouldEqual(3);
    }

    [Fact]
    async Task should_restore_reward_ticks_and_undos_on_the_same_character_stream()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var original = new EventScenario();
        await original.EventLog.AppendMany(new EventForEventSourceId[]
        {
            new("Wayfarer", new CampaignRewardTaken("beira", "")),
            new("Wayfarer", new CampaignRewardTakenBack("beira")),
            new("Wayfarer", new CampaignRewardTaken("tasalio", "+5% to Cold Resistance"))
        });
        var lines = new StringBuilder();
        await foreach (var line in AlmanacExport.Lines(original.EventLog, _json, _last, cancellation))
            lines.AppendLine(line);
        using var target = new EventScenario();
        var restore = new RestoreAlmanac(target.EventLog, Defaults.Instance.EventTypes, TimeProvider.System);
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(lines.ToString()));
        var file = (await ReadingExport.Read(input, restore.KnownTypes, _json, cancellation)).GetResult();
        (await restore.Restore(file, cancellation)).GetResult().ShouldEqual(3);
        var restored = (await target.EventLog.GetPage(EventSequencePageRequest.Forward(null, 10))).Events.ToArray();
        restored.Select(entry => entry.Context.EventSourceId.Value).ShouldEqual(["Wayfarer", "Wayfarer", "Wayfarer"]);
        restored.Select(entry => entry.Context.EventType.Id.Value).ShouldEqual(["campaign-reward-taken", "campaign-reward-taken-back", "campaign-reward-taken"]);
        JsonSerializer.SerializeToElement(restored[2].Content, _json).GetProperty("choice").GetString().ShouldEqual("+5% to Cold Resistance");
    }

    [Fact]
    async Task should_refuse_if_other_player_history_appeared_after_review()
    {
        using var target = new EventScenario();
        var restore = new RestoreAlmanac(target.EventLog, Defaults.Instance.EventTypes, TimeProvider.System);
        (await restore.IsNew(CancellationToken.None)).ShouldBeTrue();
        await target.EventLog.Append("other-league-choice", new LeagueChosen("Standard"));
        var file = new CheckedExport(new(1, _last, _first, _last, true, [], 1), [[new("league-choice", new LeagueChosen("Standard"))]]);

        (await restore.Restore(file, CancellationToken.None)).GetError().Kind.ShouldEqual(RestoreRefusal.NotNew);
        // Try the atomic write as if this player event had arrived after the last precheck.
        (await restore.AppendPlayerHistory(file, CancellationToken.None)).GetError().Kind.ShouldEqual(RestoreRefusal.NotNew);
        (await target.EventLog.GetLatest(10)).Events.Single().Context.EventSourceId.Value.ShouldEqual("other-league-choice");
    }

    [Fact]
    async Task should_read_an_event_whose_empty_value_was_left_out()
    {
        var types = Defaults.Instance.EventTypes;
        var type = types.GetEventTypeFor(typeof(CapsuleSealed));
        using var target = new EventScenario();
        var restore = new RestoreAlmanac(target.EventLog, types, TimeProvider.System);
        async Task<Result<CheckedExport, RestoreError>> Read(object content)
        {
            var lines = string.Join('\n',
                JsonSerializer.Serialize(new ExportHeader(AlmanacExport.Format, AlmanacExport.Version, _last), _json),
                JsonSerializer.Serialize(new { sequence = 0, source = "capsule", type = type.Id.Value, generation = type.Generation.Value, recordedAt = _first, content }, _json),
                JsonSerializer.Serialize(new ExportFooter(1), _json));
            using var input = new MemoryStream(Encoding.UTF8.GetBytes(lines));
            return await ReadingExport.Read(input, restore.KnownTypes, _json);
        }

        var withoutDate = new { key = 2, character = "Isolde", level = 95, league = "Standard", itemId = "", itemName = "", direction = 0, price = 0 };
        (await Read(new { note = "By 95", @lock = withoutDate, sealedAt = _first })).GetResult().Preview.ToRestore.ShouldEqual(1);
        (await Read(new { @lock = withoutDate, sealedAt = _first })).GetError().Kind.ShouldEqual(RestoreRefusal.Malformed);
    }

    [Fact]
    async Task should_keep_the_order_of_a_history_that_takes_more_than_one_batch()
    {
        const int Count = ReadingExport.MaximumBatchEvents + 3;
        using var target = new EventScenario();
        var restore = new RestoreAlmanac(target.EventLog, Defaults.Instance.EventTypes, TimeProvider.System);
        var type = Defaults.Instance.EventTypes.GetEventTypeFor(typeof(LeagueChosen));
        var lines = new StringBuilder().AppendLine(JsonSerializer.Serialize(new ExportHeader(AlmanacExport.Format, AlmanacExport.Version, _last), _json));
        for (var number = 0; number < Count; number++)
            lines.AppendLine(JsonSerializer.Serialize(new { sequence = number, source = "league-choice", type = type.Id.Value, generation = type.Generation.Value, recordedAt = _first, content = new { league = $"League {number}" } }, _json));
        lines.AppendLine(JsonSerializer.Serialize(new ExportFooter(Count), _json));
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(lines.ToString()));

        var file = (await ReadingExport.Read(input, restore.KnownTypes, _json)).GetResult();
        file.Batches.Count.ShouldEqual(2);
        (await restore.Restore(file, CancellationToken.None)).GetResult().ShouldEqual(Count);

        var latest = (await target.EventLog.GetPage(EventSequencePageRequest.Forward((ulong)(Count - 5), 10))).Events.ToArray();
        latest.Select(entry => JsonSerializer.SerializeToElement(entry.Content, _json).GetProperty("league").GetString()).ShouldEqual(Enumerable.Range(Count - 5, 5).Select(number => $"League {number}").ToArray());
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(1, true)]
    void should_only_compare_a_restored_watch_with_new_prices(int hoursFromRestore, bool watches)
    {
        var context = EventContext.Empty with { EventSourceId = Guid.NewGuid().ToString(), Occurred = _first, Tags = [RestoredHistory.At(_last)] };
        var watch = PriceWatch.Reduce(new PriceWatchSet("Standard", "orb", "Orb", PriceDirection.AtMost, 1), null, context);
        watch.SetAt.ShouldEqual(_first);
        watch.WatchesPricesAt(_last.AddHours(hoursFromRestore)).ShouldEqual(watches);
    }

    [Fact]
    void should_show_a_restored_reach_as_history_not_a_new_notice()
    {
        var context = EventContext.Empty with { EventSourceId = Guid.NewGuid().ToString(), Occurred = _first, Tags = [RestoredHistory.At(_last)] };
        var watch = PriceWatch.Reduce(new PriceWatchSet("Standard", "orb", "Orb", PriceDirection.AtMost, 1), null, context);
        var reached = PriceWatch.Reduce(new PriceTargetReached(1, _first), watch, context)!;
        reached.ReachedAt.ShouldEqual(_first);
        reached.ReachedInRestore.ShouldBeTrue();
    }
}
