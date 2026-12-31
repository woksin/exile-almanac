using ExileAlmanac.Workbench.Chances;

namespace ExileAlmanac.Workbench.Crafts.Costs;

/// <summary>
/// What a series of steps may cost, when each step is tried until it works and then the next begins. The chances are the
/// player's own; whether a real craft behaves this way is for the player to judge.
/// </summary>
/// <param name="ExpectedDivine">The average.</param>
/// <param name="HalfDivine">Half of such crafts cost this or less.</param>
/// <param name="NinetyDivine">Nine in ten of such crafts cost this or less.</param>
/// <param name="WithinLimit">The share of such crafts done within the limit, from 0 to 1.</param>
/// <param name="WithinSpent">The share of such crafts done for what was spent or less, from 0 to 1.</param>
[ReadModel]
public record CraftCost(double ExpectedDivine, double HalfDivine, double NinetyDivine, double WithinLimit, double WithinSpent)
{
    const int Resolution = 20_000;
    const double LeastChance = 0.0001;
    const int MostSteps = 12;

    // Beyond this a step goes on so rarely that it no longer matters to the 90% cost.
    const double NearlyAlways = 0.999999;

    /// <summary>Works out the cost of steps.</summary>
    /// <param name="fixedDivine">What is spent whatever happens.</param>
    /// <param name="limitDivine">Where the player means to stop.</param>
    /// <param name="spentDivine">What was spent.</param>
    /// <param name="tryDivine">What one try costs, for each step.</param>
    /// <param name="percents">The chance of one try in percent, for each step.</param>
    /// <returns>The cost. It follows from the question alone, so there is nothing to observe.</returns>
    public static CraftCost CostOfSteps(double fixedDivine, double limitDivine, double spentDivine, double[]? tryDivine, double[]? percents)
    {
        Step[] steps = [.. (tryDivine ?? []).Zip(percents ?? [], (cost, percent) => new Step(cost, Math.Clamp(percent / 100, LeastChance, 1)))
            .Where(step => step.Cost > 0 && double.IsFinite(step.Cost)).Take(MostSteps)];
        var certain = fixedDivine + steps.Where(step => step.Chance >= 1).Sum(step => step.Cost);
        var open = steps.Where(step => step.Chance < 1).ToArray();
        if (open.Length == 0)
            return new(certain, certain, certain, limitDivine >= certain ? 1 : 0, spentDivine >= certain ? 1 : 0);

        // A grid of small amounts of money, chosen so that the step reaching furthest falls exactly on it.
        var reach = open.Sum(Reach);
        var widest = open.MaxBy(Reach)!;
        var grain = widest.Cost / Math.Ceiling(widest.Cost * Resolution / reach);
        var chances = new double[(int)Math.Ceiling(reach / grain) + 2];
        chances[0] = 1;
        foreach (var step in open)
            chances = Then(chances, step.Cost / grain, step.Chance);

        for (var index = 1; index < chances.Length; index++)
            chances[index] += chances[index - 1];
        return new(
            certain + open.Sum(step => step.Cost / step.Chance), certain + (grain * Reaching(chances, 0.5)), certain + (grain * Reaching(chances, 0.9)),
            Within(chances, (limitDivine - certain) / grain), Within(chances, (spentDivine - certain) / grain));
    }

    static double Reach(Step step) => step.Cost * Binomial.TriesFor(step.Chance, NearlyAlways);

    // Adds a step to what came before it. Being done at a cost means the try before it worked, or it failed and the step was
    // still going one try earlier: next[j] = chance * before[j - cost] + (1 - chance) * next[j - cost].
    // A cost between two grid points is shared between them, which keeps the average exact.
    static double[] Then(double[] before, double cost, double chance)
    {
        var whole = (int)Math.Floor(cost + 1e-9);
        var part = Math.Max(0, cost - whole);
        var next = new double[before.Length];
        var itself = whole == 0 ? 1 - ((1 - chance) * (1 - part)) : 1;
        for (var index = whole; index < next.Length; index++)
        {
            var earlier = whole == 0 ? 0 : (1 - part) * next[index - whole];
            if (index > whole)
                earlier += part * next[index - whole - 1];
            var started = ((1 - part) * before[index - whole]) + (index > whole ? part * before[index - whole - 1] : 0);
            next[index] = ((chance * started) + ((1 - chance) * earlier)) / itself;
        }
        return next;
    }

    static int Reaching(double[] sums, double share) => Array.FindIndex(sums, sum => sum >= share - 1e-9);

    static double Within(double[] sums, double place) => place < 0 ? 0 : Math.Min(1, sums[(int)Math.Min(sums.Length - 1, Math.Floor(place + 1e-6))]);

    sealed record Step(double Cost, double Chance);
}
