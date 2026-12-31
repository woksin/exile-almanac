using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Market.Guessing.Drawing;

/// <summary>One question, with how good each answer is.</summary>
/// <param name="Kind">What is asked.</param>
/// <param name="First">The first good; when asked how many, the one to count.</param>
/// <param name="Second">The second good; when asked how many, the one it is measured against.</param>
/// <param name="Edges">Where one range ends and the next begins; empty when two goods are compared.</param>
/// <param name="TimesOff">How far off each choice is, as a factor. The right one is 1.</param>
/// <param name="Categories">The categories the question is about.</param>
public record PriceQuestion(QuestionKind Kind, PriceLine First, PriceLine Second, double[] Edges, double[] TimesOff, string[] Categories)
{
    internal static PriceQuestion Of(QuestionKind kind, PriceLine first, PriceLine second, double[] edges) => new(
        kind, first, second, edges, PriceJudging.TimesOff(kind, first.Divine, second.Divine, edges),
        PriceJudging.CategoriesOf((first.Id, first.Category), (second.Id, second.Category)));
}

/// <summary>What an orb was worth when the round was drawn.</summary>
/// <param name="Id">The orb.</param>
/// <param name="Divine">Its price in Divine Orbs.</param>
public record OrbPrice(string Id, double Divine);

/// <summary>A round of questions with the prices they are judged by.</summary>
/// <param name="Seed">What decided the draw.</param>
/// <param name="League">The league the prices are from.</param>
/// <param name="PricedAt">The end of the last hour in which a price moved.</param>
/// <param name="Questions">Ten questions, or none when too few goods have a fair price.</param>
/// <param name="Orbs">What the orbs were worth, to show every price in.</param>
[ReadModel]
public record PriceRound(int Seed, string League, DateTimeOffset? PricedAt, PriceQuestion[] Questions, OrbPrice[] Orbs)
{
    // Our own limits for "enough trade behind the price": value in Divine Orbs an hour, goods an hour, and how old the last move may be.
    const double LeastTraded = 2;
    const double FewestTraded = 1;
    static readonly TimeSpan _oldest = TimeSpan.FromDays(7);

    /// <summary>Draws a round. This is read once and never followed, so prices cannot move in the middle of a round.</summary>
    /// <param name="league">The league.</param>
    /// <param name="seed">What decides the draw.</param>
    /// <param name="models">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The round.</returns>
    public static async Task<PriceRound> DrawPriceRound(string league, int seed, IReadModels models, TimeProvider clock) =>
        From((await models.GetInstances<PriceList>()).Where(list => list.League == league), league, seed, clock.GetUtcNow());

    internal static PriceRound From(IEnumerable<PriceList> lists, string league, int seed, DateTimeOffset now)
    {
        var all = lists.ToArray();
        var items = all.SelectMany(list => list.Items).ToArray();

        // Goods the almanac has no name for yet cannot be asked about.
        var fair = all.Where(list => list.Category != Goods.NewItems).Select(list => list with { Items = [.. list.Items.Where(item => IsFair(item, now))] });
        return new(
            seed, league, items.SelectMany(item => item.Recent.TakeLast(1)).Select(point => (DateTimeOffset?)point.At).Max(),
            QuestionDraw.Draw(PriceLine.From(fair, now).DistinctBy(line => line.Id), seed),
            [.. items.Where(item => PriceJudging.IsOrb(item.ItemId)).Select(item => new OrbPrice(item.ItemId, item.Divine))]);
    }

    // The Divine Orb always costs one, so it never moves.
    static bool IsFair(PricedItem item, DateTimeOffset now) =>
        item.Divine > 0 && item.Volume >= LeastTraded && item.Volume / item.Divine >= FewestTraded &&
        (item.ItemId == Goods.Divine || (item.Recent.LastOrDefault() is { } last && last.At >= now - _oldest));
}
