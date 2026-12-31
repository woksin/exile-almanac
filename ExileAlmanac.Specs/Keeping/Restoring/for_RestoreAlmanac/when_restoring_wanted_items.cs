using System.Text;
using System.Text.Json;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.EventSequences;
using Cratis.Monads;
using ExileAlmanac.Gear.Wanted;
using ExileAlmanac.Gear.Wanted.Changing;
using ExileAlmanac.Gear.Wanted.Finding;
using ExileAlmanac.Gear.Wanted.GivingUp;
using ExileAlmanac.Gear.Wanted.Listing;
using ExileAlmanac.Gear.Wanted.Wanting;
using ExileAlmanac.Keeping.Exporting;
using ExileAlmanac.Keeping.Restoring;

namespace ExileAlmanac.Specs.Keeping.Restoring.for_RestoreAlmanac;

public class when_restoring_wanted_items : Specification
{
    [Fact]
    async Task should_keep_why_the_wishes_ended_and_what_the_player_paid()
    {
        var at = new DateTimeOffset(2026, 3, 10, 11, 0, 0, TimeSpan.Zero);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var details = new WishDetails("New ring", "Rings", "", [new("#% to Cold Resistance", null, true)], null, "");
        EventSourceId found = Guid.NewGuid().ToString();
        EventSourceId gaveUp = Guid.NewGuid().ToString();
        using var original = new EventScenario();
        await original.EventLog.AppendMany(new EventForEventSourceId[]
        {
            new(found, new ItemWanted(details, at)),
            new(found, new WantedItemChanged(details with { BudgetDivine = 4 })),
            new(found, new WantedItemFound("Item Class: Rings\nRarity: Rare\nDoom Whorl\nSapphire Ring", 2, at.AddDays(3))),
            new(gaveUp, new ItemWanted(details, at)),
            new(gaveUp, new SearchGivenUp(at.AddDays(1)))
        });
        var lines = new StringBuilder();
        await foreach (var line in AlmanacExport.Lines(original.EventLog, options, at.AddDays(4)))
            lines.AppendLine(line);
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(lines.ToString()));
        using var target = new EventScenario();
        var restore = new RestoreAlmanac(target.EventLog, Defaults.Instance.EventTypes, TimeProvider.System);
        var file = (await ReadingExport.Read(input, restore.KnownTypes, options)).GetResult();
        (await restore.Restore(file, CancellationToken.None)).GetResult().ShouldEqual(5);

        var events = (await target.EventLog.GetPage(EventSequencePageRequest.Forward(null, 10))).Events.ToArray();
        var ring = WantedItem.Reduce((ItemWanted)events[0].Content, null, events[0].Context);
        ring = WantedItem.Reduce((WantedItemChanged)events[1].Content, ring)!;
        ring = WantedItem.Reduce((WantedItemFound)events[2].Content, ring)!;
        ring.IsOpen.ShouldBeFalse();
        ring.Details.BudgetDivine.ShouldEqual(4);
        ring.PaidDivine.ShouldEqual(2);
        ring.FoundItem.ShouldEqual("Doom Whorl");
        ring.DaysSearched.ShouldEqual(3);
        var abandoned = WantedItem.Reduce((SearchGivenUp)events[4].Content, WantedItem.Reduce((ItemWanted)events[3].Content, null, events[3].Context))!;
        abandoned.IsOpen.ShouldBeFalse();
        abandoned.FoundItem.ShouldEqual("");
        abandoned.DaysSearched.ShouldEqual(1);
    }
}
