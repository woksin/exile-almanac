namespace ExileAlmanac.Workbench.Chances;

/// <summary>Plain probability for tries that all have the same chance and do not affect each other.</summary>
internal static class Binomial
{
    /// <summary>Gives the chance of each number of successes.</summary>
    /// <param name="tries">How many tries.</param>
    /// <param name="chance">The chance of one, from above 0 to 1.</param>
    /// <returns>The chances, from none to all.</returns>
    public static double[] Chances(int tries, double chance)
    {
        var chances = new double[tries + 1];
        if (chance >= 1)
        {
            chances[tries] = 1;
            return chances;
        }

        // In logarithms, so that many tries do not underflow.
        var log = tries * Math.Log(1 - chance);
        var odds = Math.Log(chance / (1 - chance));
        for (var count = 0; count <= tries; count++)
        {
            chances[count] = Math.Exp(log);
            log += Math.Log((double)(tries - count) / (count + 1)) + odds;
        }
        return chances;
    }

    /// <summary>Gives how many tries it takes until at least one success is this sure.</summary>
    /// <param name="chance">The chance of one, from above 0 to 1.</param>
    /// <param name="sure">How sure, below 1.</param>
    /// <returns>The number of tries.</returns>
    public static int TriesFor(double chance, double sure) => chance >= 1 ? 1 : (int)Math.Max(1, Math.Ceiling((Math.Log(1 - sure) / Math.Log(1 - chance)) - 1e-9));
}
