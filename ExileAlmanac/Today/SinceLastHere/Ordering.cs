namespace ExileAlmanac.Today.SinceLastHere;

/// <summary>
/// The kind of a briefing line. The numbers are the order of interest, most interesting first: what the player asked to be told,
/// then what they did, then what the market did to what they own, then what is still waiting for them.
/// </summary>
public enum BriefingKind
{
    /// <summary>Not a line.</summary>
    Unknown = 0,

    /// <summary>A watched item reached the player's price.</summary>
    WatchReached = 1,

    /// <summary>A time capsule is ready to open.</summary>
    CapsuleReady = 2,

    /// <summary>A new fastest time in a map.</summary>
    FastestTime = 3,

    /// <summary>Play that was recorded.</summary>
    Played = 4,

    /// <summary>The price of something the player owns moved.</summary>
    PriceMoved = 5,

    /// <summary>What the last count is worth now against then.</summary>
    Worth = 6,

    /// <summary>Offers that have waited longer than usual.</summary>
    WaitingSales = 7,

    /// <summary>Crafts that are still underway.</summary>
    OpenCrafts = 8
}

/// <summary>Picks the lines of a briefing and puts them in order.</summary>
public static class Ordering
{
    /// <summary>The most lines a briefing has.</summary>
    public const int Lines = 6;

    const int PerKind = 2;

    /// <summary>
    /// Every kind gets its best line in before any kind gets a second one, at most two of a kind and six in all.
    /// What is picked is shown by kind, in the order of <see cref="BriefingKind"/>.
    /// </summary>
    /// <param name="lines">All candidate lines, the best of each kind first.</param>
    /// <returns>The briefing.</returns>
    public static BriefingLine[] Choose(IEnumerable<BriefingLine> lines) =>
        [.. lines.GroupBy(line => line.Kind)
            .SelectMany(kind => kind.Take(PerKind).Select((line, rank) => (Line: line, Rank: rank)))
            .OrderBy(ranked => ranked.Rank).ThenBy(ranked => ranked.Line.Kind)
            .Take(Lines)
            .OrderBy(ranked => ranked.Line.Kind).ThenBy(ranked => ranked.Rank)
            .Select(ranked => ranked.Line)];
}
