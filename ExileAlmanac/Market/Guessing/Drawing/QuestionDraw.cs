using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Market.Guessing.Drawing;

/// <summary>Chooses the questions of a round. The same goods and seed always give the same questions.</summary>
internal static class QuestionDraw
{
    /// <summary>Goods closer than this are not worth telling apart.</summary>
    internal const double ClosestRatio = 1.25;

    const double FewestForOne = 2;
    const double MostForOne = 500;
    const double ClearOfEdge = 1.1;

    // Half the questions compare two goods and half ask how many, each a little harder than the one before.
    static readonly (double From, double To)[] _ratios = [(8, 20), (5, 8), (3, 5), (2, 3), (ClosestRatio, 2)];
    static readonly double[] _rangeWidths = [5, 4, 3, 2.5, 2];

    /// <summary>Draws the questions.</summary>
    /// <param name="goods">The goods with a fair price.</param>
    /// <param name="seed">What decides the draw.</param>
    /// <returns>Ten questions, or none when the goods cannot fill a round.</returns>
    internal static PriceQuestion[] Draw(IEnumerable<PriceLine> goods, int seed)
    {
        var random = new Random(seed);
        var shuffled = goods.OrderBy(good => good.Id, StringComparer.Ordinal).ToArray();
        var orbs = shuffled.Where(good => PriceJudging.IsOrb(good.Id)).ToArray();
        random.Shuffle(shuffled);
        var unused = shuffled.ToList();
        var questions = new List<PriceQuestion>();
        for (var step = 0; step < _ratios.Length; step++)
        {
            if (WorthMore(unused, _ratios[step]) is not { } compared) return [];
            unused.RemoveAll(good => good == compared.First || good == compared.Second);
            if (HowMany(unused, orbs, _rangeWidths[step], random) is not { } counted) return [];
            unused.RemoveAll(good => good == counted.First || good == counted.Second);
            questions.AddRange([compared, counted]);
        }
        return [.. questions];
    }

    static PriceQuestion? WorthMore(List<PriceLine> goods, (double From, double To) ratios)
    {
        var pairs = goods.SelectMany((first, index) => goods.Skip(index + 1).Select(second => (First: first, Second: second, Ratio: Ratio(first, second))))
            .Where(pair => pair.Ratio >= ClosestRatio);
        var middle = Math.Sqrt(ratios.From * ratios.To);
        var pair = pairs.FirstOrDefault(candidate => candidate.Ratio >= ratios.From && candidate.Ratio < ratios.To);
        if (pair.First is null) pair = pairs.OrderBy(candidate => Math.Abs(Math.Log(candidate.Ratio / middle))).FirstOrDefault();
        return pair.First is null ? null : PriceQuestion.Of(QuestionKind.WorthMore, pair.First, pair.Second, []);
    }

    static PriceQuestion? HowMany(List<PriceLine> goods, PriceLine[] orbs, double width, Random random)
    {
        foreach (var good in goods)
        {
            random.Shuffle(orbs);
            foreach (var orb in orbs.Where(orb => orb.Id != good.Id && Ratio(orb, good) is >= FewestForOne and <= MostForOne))
            {
                var (cheap, dear) = good.Divine < orb.Divine ? (good, orb) : (orb, good);
                if (EdgesAround(dear.Divine / cheap.Divine, width, random) is { } edges) return PriceQuestion.Of(QuestionKind.HowMany, cheap, dear, edges);
            }
        }
        return null;
    }

    /// <summary>Lays four ranges so the amount falls in a random one of them, clear of every edge.</summary>
    static double[]? EdgesAround(double amount, double width, Random random)
    {
        int[] ranges = [0, 1, 2, 3];
        random.Shuffle(ranges);

        // Without this the amount would always sit in the middle of its range.
        var shift = 0.3 + (random.NextDouble() * 0.4);
        return ranges.Select(range => Enumerable.Range(0, 3).Select(edge => Rounded(amount * Math.Pow(width, edge - range + shift))).ToArray())
            .FirstOrDefault(edges => edges[0] >= 2 && edges[0] < edges[1] && edges[1] < edges[2] &&
                edges.All(edge => Math.Max(edge / amount, amount / edge) >= ClearOfEdge));
    }

    static double Rounded(double value)
    {
        var step = value < 10 ? 1 : Math.Pow(10, Math.Floor(Math.Log10(value))) / 2;
        return Math.Round(value / step) * step;
    }

    static double Ratio(PriceLine one, PriceLine other) => Math.Max(one.Divine / other.Divine, other.Divine / one.Divine);
}
