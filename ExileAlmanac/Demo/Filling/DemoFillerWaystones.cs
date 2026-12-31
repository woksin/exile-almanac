using ExileAlmanac.Atlas.Bosses;
using ExileAlmanac.Atlas.Waystones.Opening;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Demo.Filling;

/// <summary>The waystones the invented player opened. They came after the first demo too, so they have a mark of their own.</summary>
public sealed partial class DemoFiller
{
    // Invented, in the wording of copied waystones. The first is given to deadly maps more often, so that the table has something to show.
    static readonly string[] _modifiers =
    [
        "Players have 40% less Recovery Rate of Life and Energy Shield", "25% more Monster Life", "Players are cursed with Enfeeble",
        "30% increased Rarity of Items found in this Area", "Monsters deal 20% of Damage as Extra Fire", "Area has patches of Chilled Ground"
    ];

    /// <summary>The last waystone written.</summary>
    internal static readonly Guid LastWaystone = Id("waystone last");

    async Task OpenWaystones(PlayEntry[] entries, CancellationToken cancellationToken)
    {
        var runs = entries.Index()
            .Where(step => step.Item.Kind == PlayEntryKind.Area && !BossArenas.Holds(RunOf(step.Item)) && AreaCatalog.Find(step.Item.Subject).Kind == AreaKind.Map)
            .GroupBy(step => RunOf(step.Item))
            .Select(run => (run.Key, run.First().Item.At, Died: run.Any(step => entries.Skip(step.Index + 1).TakeWhile(entry => entry.Kind != PlayEntryKind.Area).Any(entry => entry.Kind == PlayEntryKind.Death))))
            .ToArray();
        foreach (var (at, (run, startedAt, died)) in runs.Index())
        {
            // One in five was not written down, as with a real player. The newest always is, since it is the mark.
            var last = at == runs.Length - 1;
            if (!last && at % 5 == 4)
                continue;
            string[] modifiers = [.. _modifiers.Where((_, place) => place == 0 ? at % 4 == 0 || (died && at % 3 != 0) : (at + (place * place)) % (place + 2) < 2)];
            await Tell(
                new OpenWaystone(
                    last ? LastWaystone : Id($"waystone {run}"), "Waystone (Tier 15)", "Rare", 15, false, false,
                    [$"Waystone Drop Chance: +{100 + (at % 6 * 5)}%"], modifiers, startedAt.AddSeconds(-20)),
                cancellationToken);
        }
    }
}
