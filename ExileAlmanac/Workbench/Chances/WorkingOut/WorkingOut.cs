namespace ExileAlmanac.Workbench.Chances.WorkingOut;

/// <summary>How a result compares with what chance alone gives.</summary>
public enum Luck
{
    Ordinary = 0,
    Unlucky = 1,
    VeryUnlucky = 2,
    Lucky = 3,
    VeryLucky = 4
}

/// <summary>How likely it is to get a number of successes within a range.</summary>
/// <param name="From">The fewest.</param>
/// <param name="To">The most.</param>
/// <param name="Chance">The chance, from 0 to 1.</param>
public record ChanceBar(int From, int To, double Chance);

/// <summary>What a chance and a number of tries come to. The player gives both; nothing here is known about the game.</summary>
/// <param name="Percent">The chance of one try, in percent.</param>
/// <param name="Tries">How many tries.</param>
/// <param name="AtLeastOne">The chance of at least one.</param>
/// <param name="HalfTries">Tries until at least one is as likely as not.</param>
/// <param name="NinetyTries">Tries until at least one is 90% sure.</param>
/// <param name="NinetyNineTries">Tries until at least one is 99% sure.</param>
/// <param name="AtLeastWanted">The chance of the wanted number or more.</param>
/// <param name="Expected">How many to expect on average.</param>
/// <param name="GotOrFewer">The chance of the number the player got, or fewer.</param>
/// <param name="GotOrMore">The chance of the number the player got, or more.</param>
/// <param name="Luck">How that compares with what chance alone gives.</param>
/// <param name="Bars">How likely each outcome is, without the ones that hardly ever happen.</param>
[ReadModel]
public record ChanceAnswer(
    double Percent, int Tries, double AtLeastOne, int HalfTries, int NinetyTries, int NinetyNineTries, double AtLeastWanted,
    double Expected, double GotOrFewer, double GotOrMore, Luck Luck, ChanceBar[] Bars)
{
    const double LeastPercent = 0.0001;
    const int MostTries = 100_000;
    const int MostBars = 40;
    const double Unusual = 0.1;
    const double Rare = 0.01;
    const double HardlyEver = 0.001;

    /// <summary>Works out the odds. Numbers outside what makes sense are taken as the nearest that does.</summary>
    /// <param name="percent">The chance of one try, in percent.</param>
    /// <param name="tries">How many tries.</param>
    /// <param name="wanted">How many the player hopes for.</param>
    /// <param name="got">How many the player got.</param>
    /// <returns>The answer. It follows from the question alone, so there is nothing to observe.</returns>
    public static ChanceAnswer WorkOut(double percent, int tries, int wanted, int got)
    {
        percent = double.IsNaN(percent) ? LeastPercent : Math.Clamp(percent, LeastPercent, 100);
        tries = Math.Clamp(tries, 1, MostTries);
        var chance = percent / 100;
        var chances = Binomial.Chances(tries, chance);
        var fewer = Sum(chances, 0, Math.Clamp(got, 0, tries));
        var more = Sum(chances, Math.Clamp(got, 0, tries), tries);
        return new(
            percent, tries, Sum(chances, 1, tries), Binomial.TriesFor(chance, 0.5), Binomial.TriesFor(chance, 0.9), Binomial.TriesFor(chance, 0.99),
            Sum(chances, Math.Max(0, wanted), tries), tries * chance, fewer, more, Judge(fewer, more), Draw(chances));
    }

    static double Sum(double[] chances, int from, int to) => from > to ? 0 : Math.Min(1, chances[from..(to + 1)].Sum());

    static Luck Judge(double fewer, double more) => (fewer, more) switch
    {
        ( <= Rare, _) => Luck.VeryUnlucky,
        ( <= Unusual, _) => Luck.Unlucky,
        (_, <= Rare) => Luck.VeryLucky,
        (_, <= Unusual) => Luck.Lucky,
        _ => Luck.Ordinary
    };

    static ChanceBar[] Draw(double[] chances)
    {
        var first = EdgeOf(chances);
        var last = chances.Length - 1 - EdgeOf([.. chances.Reverse()]);
        var width = Math.Max(1, (int)Math.Ceiling((last - first + 1) / (double)MostBars));
        return [.. Enumerable.Range(0, ((last - first) / width) + 1).Select(bar =>
        {
            var from = first + (bar * width);
            var to = Math.Min(from + width - 1, last);
            return new ChanceBar(from, to, Sum(chances, from, to));
        })];
    }

    static int EdgeOf(double[] chances)
    {
        var sum = 0d;
        return Math.Max(0, Array.FindIndex(chances, chance => (sum += chance) > HardlyEver));
    }
}
