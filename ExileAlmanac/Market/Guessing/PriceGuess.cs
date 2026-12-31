using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Market.Guessing;

/// <summary>What a question asks.</summary>
public enum QuestionKind
{
    /// <summary>Which of two goods is worth more. The choices are the first and the second.</summary>
    WorthMore = 0,

    /// <summary>How many of the first good one of the second is worth. The choices are the ranges between the edges.</summary>
    HowMany = 1
}

/// <summary>A good in a question, at the price it had in that round.</summary>
/// <param name="ItemId">The item, as the price board identifies it.</param>
/// <param name="Name">Its name.</param>
/// <param name="Category">Its category.</param>
/// <param name="Divine">Its price in Divine Orbs.</param>
public record GuessedGood(string ItemId, string Name, string Category, double Divine);

/// <summary>One question and what the player chose.</summary>
/// <param name="Kind">What was asked.</param>
/// <param name="First">The first good.</param>
/// <param name="Second">The second good.</param>
/// <param name="Edges">Where one range ends and the next begins, lowest first; empty when goods were compared.</param>
/// <param name="Chosen">The choice, counted from 0.</param>
public record PriceGuess(QuestionKind Kind, GuessedGood First, GuessedGood Second, double[] Edges, int Chosen)
{
    /// <summary>Gives how far off the choice was.</summary>
    /// <returns>A factor; 1 when it was right.</returns>
    internal double TimesOff() => PriceJudging.TimesOff(Kind, First.Divine, Second.Divine, Edges)[Chosen];

    /// <summary>Gives the categories the question was about.</summary>
    /// <returns>One or two categories.</returns>
    internal string[] Categories() => PriceJudging.CategoriesOf((First.ItemId, First.Category), (Second.ItemId, Second.Category));
}

/// <summary>Says how good an answer is, for the question on screen and for a recorded guess alike.</summary>
public static class PriceJudging
{
    static readonly string[] _orbs = [Goods.Divine, Goods.Exalted, Goods.Chaos];

    /// <summary>Gives how far off each choice is, as a factor. The right one is 1.</summary>
    /// <param name="kind">What is asked.</param>
    /// <param name="first">The price of the first good.</param>
    /// <param name="second">The price of the second good.</param>
    /// <param name="edges">The edges between the ranges.</param>
    /// <returns>A factor for each choice. For a range it is measured from its nearest edge, so it is the least the player was off.</returns>
    public static double[] TimesOff(QuestionKind kind, double first, double second, double[] edges)
    {
        if (kind == QuestionKind.WorthMore) return [Math.Max(1, second / first), Math.Max(1, first / second)];
        var amount = second / first;
        return [.. Enumerable.Range(0, edges.Length + 1).Select(range =>
        {
            if (range < edges.Length && amount >= edges[range]) return amount / edges[range];
            return range > 0 && amount < edges[range - 1] ? edges[range - 1] / amount : 1;
        })];
    }

    /// <summary>Whether an item is one that prices are counted in.</summary>
    /// <param name="itemId">The item.</param>
    /// <returns>True for the Divine, Exalted and Chaos Orb.</returns>
    internal static bool IsOrb(string itemId) => _orbs.Contains(itemId);

    /// <summary>Gives the categories a question teaches. An orb that something else is measured in says nothing about its own category.</summary>
    /// <param name="goods">The goods with their categories.</param>
    /// <returns>One or two categories.</returns>
    internal static string[] CategoriesOf(params (string ItemId, string Category)[] goods)
    {
        var measured = goods.Where(good => !IsOrb(good.ItemId)).ToArray();
        return [.. (measured.Length > 0 ? measured : goods).Select(good => good.Category).Distinct()];
    }
}
