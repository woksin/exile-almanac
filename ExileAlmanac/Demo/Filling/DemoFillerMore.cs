using ExileAlmanac.Atlas.Drops.Finding;
using ExileAlmanac.Atlas.Strategies.Starting;
using ExileAlmanac.Atlas.Waystones;
using ExileAlmanac.Atlas.Waystones.Adding;
using ExileAlmanac.Builds;
using ExileAlmanac.Builds.Saving;
using ExileAlmanac.Builds.Follow.Following;
using ExileAlmanac.Builds.TreePlans;
using ExileAlmanac.Builds.TreePlans.Keeping;
using ExileAlmanac.Campaign.Levelling.Noting;
using ExileAlmanac.Gear.Resistances.Panel;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Markers.Marking;
using ExileAlmanac.Journal.Sessions.Recording;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Recap.Capsules;
using ExileAlmanac.Recap.Capsules.Sealing;
using ExileAlmanac.Recap.LookingBack;
using ExileAlmanac.Recap.LookingBack.Choosing;
using ExileAlmanac.Recap.LookingBack.WritingDown;
using ExileAlmanac.Workbench.Searches.Saving;

namespace ExileAlmanac.Demo.Filling;

/// <summary>
/// The parts of the invented player that came after the first demo. They have marks of their own, so an almanac filled
/// before they existed gets them once. Every command names what it adds, so a stop halfway adds nothing twice.
/// </summary>
public sealed partial class DemoFiller
{
    /// <summary>The last thing written without prices.</summary>
    internal static readonly Guid Capsule = Id("capsule date");

    /// <summary>The last thing written with prices.</summary>
    internal static readonly Guid LastDrop = Id("drop 4");

    async Task WriteDownMore(PlayEntry[] entries, CancellationToken cancellationToken)
    {
        PlayEntry[] levels = [.. entries.Where(entry => entry.Kind == PlayEntryKind.Level && entry.Subject == InventedLog.Second)];
        await SaveBuilds(levels, cancellationToken);

        // One note for places the campaign goes through, for the next character.
        await Tell(new NoteArea("G1_2", "Grab the waypoint before the side path."), cancellationToken);
        await Tell(new NoteArea("G2_1", "Good place to sell and repair links."), cancellationToken);
        await Tell(new NoteArea("G3_1", "Watch the ground. Take it slowly."), cancellationToken);

        await Tell(new NotePanelResistances(InventedLog.Second, 75, 72, 68, 4), cancellationToken);
        await Tell(new StartStrategy(Id("strategy"), "Open everything", "Clear every chest and shrine before the boss, and note what drops."), cancellationToken);

        await Tell(new AddWaystoneRule(Id("rule recovery"), WaystoneWish.Avoid, "less Recovery Rate", null, null, "Died twice on these maps"), cancellationToken);
        await Tell(new AddWaystoneRule(Id("rule curse"), WaystoneWish.Avoid, "cursed with", null, null, "Too slow to kite"), cancellationToken);
        await Tell(new AddWaystoneRule(Id("rule rarity"), WaystoneWish.LookFor, "increased Rarity of Items", 20, null, "Worth the extra danger"), cancellationToken);

        await Tell(new SaveSearch(Id("search rings"), "Rings with life", "\"maximum life\" \"resistance\""), cancellationToken);
        await Tell(new SaveSearch(Id("search wands"), "Wands worth a look", "\"lightning spell\" \"cast speed\""), cancellationToken);

        var today = clock.GetLocalNow().Date;
        await Tell(new MarkDay(Id("mark wand"), today.AddDays(-9).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), "Bought a new wand"), cancellationToken);
        await Tell(new MarkDay(Id("mark tree"), today.AddDays(-4).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), "Moved passives toward energy shield"), cancellationToken);

        await Tell(new ChooseSomethingToTry(Id("try"), PlayMeasure.DeathsPerHour, "Leave a fight when the flask is empty"), cancellationToken);
        await Tell(new WriteThoughtDown(Id("thought"), PlayMeasure.TownShare, "I sort loot too long between maps."), cancellationToken);

        var level = levels[^1].Number;
        await Tell(new SealCapsule(Id("capsule level"), "Did the storm build hold up?", CapsuleKey.Level, null, InventedLog.Second, level + 3, "", "", default, 0), cancellationToken);
        // A date capsule has to open later than it is sealed, so this one is ready a minute after the demo is filled.
        await Tell(new SealCapsule(Id("capsule soon"), "The first one to open: what did you expect to have changed?", CapsuleKey.Date, clock.GetUtcNow().AddMinutes(1), "", 0, "", "", default, 0), cancellationToken);
        await Tell(new SealCapsule(Capsule, "What were you hoping to afford by now?", CapsuleKey.Date, clock.GetUtcNow().AddDays(30), "", 0, "", "", default, 0), cancellationToken);
    }

    async Task SaveBuilds(PlayEntry[] levels, CancellationToken cancellationToken)
    {
        var final = levels[^1].Number;
        (int Level, string Note)[] versions =
        [
            (Math.Min(34, final), "First maps of the campaign behind me. Spark does the work."),
            (Math.Min(52, final), "Added Orb of Storms and more energy shield."),
            (final, "Gave up one small branch for another and fixed resistances.")
        ];
        var used = DateTimeOffset.MinValue;
        var reached = 0;
        foreach (var (at, (target, note)) in versions.Index())
        {
            var entry = levels.First(step => step.Number >= target);
            (used, reached) = (entry.At, entry.Number);
            await Tell(new SaveBuild(Id($"build {at}"), InventedLog.Second, InventedBuild.Code(at + 1, reached), note, used), cancellationToken);
        }

        await Tell(new FollowBuild(InventedLog.Second, "Spark into maps", InventedBuild.GuideCode(reached), "An invented guide for this demo.", null), cancellationToken);

        var taken = InventedBuild.Passives(InventedBuild.Versions, reached);
        int[] next = [.. InventedBuild.Route.Where(id => !taken.Contains(id)).Take(8)];
        await Tell(
            new KeepTreePlan(Id("tree plan"), InventedLog.Second, "Toward more lightning", InventedBuild.Class, InventedBuild.Ascendancy, Math.Min(100, reached + next.Length),
                [next[^1]], [.. next.Select(id => new PlannedPassive(id, 0))], [], [.. taken.Select(id => new AllocatedPassive(id, 0))]),
            cancellationToken);
    }

    async Task TradeMore(string league, Dictionary<string, PricedItem> prices, PlayEntry[] entries, CancellationToken cancellationToken)
    {
        if (prices.TryGetValue("Omen of Whittling", out var omen))
            await Tell(new SealCapsule(Id("capsule price"), "Would you still buy it at this price?", CapsuleKey.Price, null, "", 0, league, omen.ItemId, PriceDirection.AtLeast, Math.Round(omen.Divine * 1.5, 3)), cancellationToken);

        // The newest maps, the same ones the notes are about.
        string[] runs = [.. Runs(entries).TakeLast(4)];
        (int Run, string Name, int Stack)[] drops = [(0, "Exalted Orb", 2), (1, "Divine Orb", 1), (1, "Orb of Annulment", 1), (2, "Chaos Orb", 3), (3, "Exalted Orb", 1)];
        foreach (var (at, (run, name, stack)) in drops.Index())
            await Tell(new LogDrop(Id($"drop {at}"), league, InventedItems.Stack(name, stack), runs[run]), cancellationToken);
    }
}
