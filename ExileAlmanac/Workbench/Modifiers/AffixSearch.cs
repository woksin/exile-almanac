using static ExileAlmanac.Workbench.Modifiers.ModifierCatalog;
using static ExileAlmanac.Workbench.Modifiers.ModifierCopy;

namespace ExileAlmanac.Workbench.Modifiers;

/// <summary>Explains a plain copy by adding the ranges of every affix that contributes to a displayed line.</summary>
internal sealed class AffixSearch(Copied[] lines, int slots)
{
    internal const int WorkLimit = 24_000;
    const int ExplanationLimit = 32;
    const int LineLimit = 18; // Six affixes, with at most three lines each in the bundled data.

    readonly List<Placed> _candidates = [];
    readonly List<Placed[]> _answers = [];
    readonly HashSet<string> _visited = [];
    readonly List<Placed> _chosen = [];
    readonly int[] _coverage = new int[lines.Length];
    readonly Interval[][] _sum = [.. lines.Select(line => new Interval[line.Line.Numbers.Length])];
    int _work;
    bool _limited;

    internal sealed record Placed(int Id, Tier Tier, int[] At);
    internal sealed record Result(Placed[][] Answers, bool Limited, int Work);

    internal Result Find(IEnumerable<Tier> tiers)
    {
        if (lines.Length > LineLimit)
            return new([], true, 0);
        if (lines.Any(line => line.Line.Numbers.Any(number => !double.IsFinite(number))))
            return new([], false, 0);

        foreach (var tier in tiers)
        {
            AddPlacements(tier, new int[tier.Entry.Lines.Length], 0);
            if (_limited)
                return new([], true, _work);
        }

        var byLine = Enumerable.Range(0, lines.Length).Select(index => _candidates.Where(candidate => candidate.At.Contains(index)).ToArray()).ToArray();
        var directions = byLine.Select((candidates, line) => Directions(candidates, line)).ToArray();
        Visit(byLine, directions, 0, 0);
        return new(_limited ? [] : [.. _answers], _limited, _work);
    }

    void AddPlacements(Tier tier, int[] at, int part)
    {
        if (part == at.Length)
        {
            _candidates.Add(new(_candidates.Count, tier, [.. at]));
            return;
        }
        var template = tier.Entry.Lines[part];
        for (var index = 0; index < lines.Length; index++)
        {
            if (!Spend())
                return;
            var copied = lines[index].Line;
            if (SignatureMatches(template, copied) && !at.AsSpan(0, part).Contains(index))
            {
                at[part] = index;
                AddPlacements(tier, at, part + 1);
            }
        }
    }

    void Visit(Placed[][] byLine, (bool Up, bool Down)[][] directions, int prefixes, int suffixes)
    {
        if (!Spend() || !_visited.Add(string.Join(',', _chosen.Select(candidate => candidate.Id).Order())))
            return;
        var unmet = -1;
        for (var line = 0; line < lines.Length; line++)
        {
            if (CannotReach(line, directions[line]))
                return;
            if (!Fits(line) && (unmet < 0 || byLine[line].Length < byLine[unmet].Length))
                unmet = line;
        }
        if (unmet < 0)
        {
            _answers.Add([.. _chosen.OrderBy(candidate => candidate.Id)]);
            if (_answers.Count > ExplanationLimit)
                _limited = true;
        }
        if (_limited || prefixes + suffixes == slots * 2)
            return;

        // A not-yet-explained line must be covered by some remaining affix. Try those first, regardless of catalog order.
        foreach (var candidate in unmet < 0 ? (IEnumerable<Placed>)_candidates : byLine[unmet])
        {
            if (!Spend())
                return;
            var isPrefix = candidate.Tier.Entry.Side == "prefix";
            if ((isPrefix ? prefixes : suffixes) >= slots || _chosen.Any(chosen =>
                chosen.Tier.Entry.Groups.Intersect(candidate.Tier.Entry.Groups, StringComparer.Ordinal).Any()))
                continue;

            _chosen.Add(candidate);
            Adjust(candidate, 1);
            Visit(byLine, directions, prefixes + (isPrefix ? 1 : 0), suffixes + (isPrefix ? 0 : 1));
            Adjust(candidate, -1);
            _chosen.RemoveAt(_chosen.Count - 1);
        }
    }

    bool Fits(int line) => _coverage[line] > 0 && _sum[line].Select((range, number) => range.Includes(lines[line].Line.Numbers[number])).All(fits => fits);

    bool CannotReach(int line, (bool Up, bool Down)[] directions)
    {
        for (var number = 0; number < directions.Length; number++)
        {
            var target = lines[line].Line.Numbers[number];
            var sum = _sum[line][number];
            if (!directions[number].Down && target < sum.Low - 1e-7 || !directions[number].Up && target > sum.High + 1e-7)
                return true;
        }
        return false;
    }

    (bool Up, bool Down)[] Directions(Placed[] candidates, int line) => [.. lines[line].Line.Numbers.Select((_, number) =>
    {
        var spans = candidates.Select(candidate => candidate.Tier.Entry.Lines[Array.IndexOf(candidate.At, line)].Ranges[number]);
        return (spans.Any(range => range.High > 0), spans.Any(range => range.Low < 0));
    })];

    void Adjust(Placed candidate, int step)
    {
        for (var part = 0; part < candidate.At.Length; part++)
        {
            var line = candidate.At[part];
            _coverage[line] += step;
            var ranges = candidate.Tier.Entry.Lines[part].Ranges;
            for (var number = 0; number < ranges.Length; number++)
                _sum[line][number] = _coverage[line] == 0 ? default : _sum[line][number].Plus(new(ranges[number].Low * step, ranges[number].High * step));
        }
    }

    bool Spend()
    {
        if (_limited || _work >= WorkLimit)
        {
            _limited = true;
            return false;
        }
        _work++;
        return true;
    }

    static bool SignatureMatches(Template template, Gear.Reading.ItemLine copied) =>
        template.Stat.Equals(copied.Stat, StringComparison.OrdinalIgnoreCase) && template.Ranges.Length == copied.Numbers.Length;
}
