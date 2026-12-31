using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Vault.Hindsight.Crafting;

/// <summary>What the materials of a craft cost, beside what they would cost now.</summary>
/// <param name="Id">The craft.</param>
/// <param name="Goal">What the player set out to make.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="SpentDivine">What the materials cost when they were used, without the base item.</param>
/// <param name="NowDivine">What the same materials cost now.</param>
[ReadModel]
public record CraftHindsight(string Id, string Goal, DateTimeOffset StartedAt, double SpentDivine, double NowDivine)
{
    /// <summary>Every craft in a league that used something, the latest first.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The crafts, again after every change.</returns>
    public static ISubject<IEnumerable<CraftHindsight>> CraftsInHindsight(string league, IReadModels models) =>
        models.Observe<Craft>().CombineLatest(models.Observe<PriceList>(), (crafts, prices) =>
            From(crafts.Where(craft => craft.League == league), new(prices.Where(list => list.League == league)))).AsLiveQuery();

    static IEnumerable<CraftHindsight> From(IEnumerable<Craft> crafts, LaterPrices prices) =>
        [.. crafts.Where(craft => craft.Steps.Length > 0).OrderByDescending(craft => craft.StartedAt).Select(craft => new CraftHindsight(
            craft.Id.Value.ToString(), craft.Goal, craft.StartedAt, craft.Steps.Sum(step => step.Count * step.DivineEach),
            craft.Steps.Sum(step => step.Count * (prices.Now(step.ItemId) ?? step.DivineEach))))];
}
