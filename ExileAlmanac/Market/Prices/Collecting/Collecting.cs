using Cratis.Arc.Commands;
using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Market.Prices.Collecting;

/// <summary>
/// Records the prices of one category. Only prices that moved enough since they were last recorded are kept,
/// so a quiet market costs nothing.
/// </summary>
/// <param name="ListId">The league and category.</param>
/// <param name="League">The league.</param>
/// <param name="Category">The category.</param>
/// <param name="Prices">Every price in the category.</param>
/// <param name="SeenAt">When the hour that gave the prices ended.</param>
[Command]
[ProtocolOnly]
public record RecordPrices(PriceListId ListId, string League, string Category, SeenPrice[] Prices, DateTimeOffset SeenAt)
{
    /// <summary>The smallest relative move worth recording.</summary>
    public const double SmallestMove = 0.02;

    public IEnumerable<object> Handle([LookUpBy(nameof(ListId))] PriceList? list)
    {
        var known = (list?.Items ?? []).ToDictionary(item => item.ItemId);
        var moved = Prices.Where(price => !known.TryGetValue(price.ItemId, out var before) || Moved(before.Divine, price.Divine)).ToArray();
        if (moved.Length > 0)
            yield return new PricesMoved(League, Category, moved, SeenAt);
    }

    static bool Moved(double before, double now) => Math.Abs(now - before) >= before * SmallestMove;
}

public class RecordPricesValidator : CommandValidator<RecordPrices>
{
    public RecordPricesValidator()
    {
        RuleFor(command => command.League).NotEmpty();
        RuleFor(command => command.Category).NotEmpty();
        RuleForEach(command => command.Prices).ChildRules(price =>
        {
            price.RuleFor(value => value.ItemId).NotEmpty().MaximumLength(200);
            price.RuleFor(value => value.Name).NotEmpty().MaximumLength(200);
            price.RuleFor(value => value.Divine).GreaterThan(0);
        });
    }
}

[EventType("prices-moved")]
public record PricesMoved(string League, string Category, SeenPrice[] Prices, DateTimeOffset MovedAt);
