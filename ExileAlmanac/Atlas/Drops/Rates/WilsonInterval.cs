namespace ExileAlmanac.Atlas.Drops.Rates;

/// <summary>
/// The Wilson score interval at 95%: the range of true shares that make the seen one unsurprising. Unlike the plain "share plus
/// or minus an error" it stays between 0 and 1 and still says something when nothing was found.
/// E. B. Wilson, "Probable inference, the law of succession, and statistical inference", JASA 22 (1927).
/// </summary>
/// <param name="Low">The lower end, from 0 to 1.</param>
/// <param name="High">The upper end, from 0 to 1.</param>
public record WilsonInterval(double Low, double High)
{
    const double Z = 1.959964;

    /// <summary>Gives the range for a share.</summary>
    /// <param name="hits">How many times it happened.</param>
    /// <param name="tries">Out of how many, at least one.</param>
    /// <returns>The range.</returns>
    public static WilsonInterval For(int hits, int tries)
    {
        var share = (double)hits / tries;
        var scale = 1 + (Z * Z / tries);
        var middle = (share + (Z * Z / (2 * tries))) / scale;
        var reach = Z * Math.Sqrt((share * (1 - share) / tries) + (Z * Z / (4d * tries * tries))) / scale;
        return new(hits == 0 ? 0 : middle - reach, hits == tries ? 1 : middle + reach);
    }
}
