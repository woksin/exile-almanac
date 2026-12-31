namespace ExileAlmanac.Finding.Matching;

/// <summary>
/// Orders what a typed text finds: names that start with it, then names where a word starts with it,
/// then names that contain it anywhere. The page list in the browser follows the same rule.
/// </summary>
public static class Ranking
{
    /// <summary>The most of one kind worth showing.</summary>
    public const int PerKind = 8;

    /// <summary>Picks the best matches. Within a rank the order of the candidates is kept.</summary>
    /// <typeparam name="T">Type of candidate.</typeparam>
    /// <param name="candidates">What to look through, in the order equal matches should appear.</param>
    /// <param name="text">What was typed.</param>
    /// <param name="names">The names a candidate answers to.</param>
    /// <returns>At most <see cref="PerKind"/> matches, best first.</returns>
    public static IEnumerable<T> Best<T>(IEnumerable<T> candidates, string text, Func<T, IEnumerable<string>> names)
    {
        var typed = text.Trim();
        if (typed.Length == 0)
            return [];

        return candidates
            .Select(candidate => (Candidate: candidate, Rank: names(candidate).Select(name => RankOf(name, typed)).Min()))
            .Where(match => match.Rank is not null)
            .OrderBy(match => match.Rank)
            .Take(PerKind)
            .Select(match => match.Candidate);
    }

    static int? RankOf(string name, string typed)
    {
        var found = name.IndexOf(typed, StringComparison.OrdinalIgnoreCase);
        if (found <= 0)
            return found == 0 ? 0 : null;

        for (; found >= 0; found = name.IndexOf(typed, found + 1, StringComparison.OrdinalIgnoreCase))
        {
            if (!char.IsLetterOrDigit(name[found - 1]))
                return 1;
        }
        return 2;
    }
}
