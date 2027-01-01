using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Vault.Items;
using static ExileAlmanac.Workbench.Modifiers.ModifierCatalog;
using static ExileAlmanac.Workbench.Modifiers.ModifierCopy;

namespace ExileAlmanac.Workbench.Modifiers;

/// <summary>A released equipment base, without its internal spawn tags.</summary>
public record ModifierBase(int Id, string Name, string ItemClass);

/// <summary>One number in a displayed stat. An added-up roll has no separate value to place in the range.</summary>
public record ModifierRoll(string Range, double? Value, double? Percent);

/// <summary>A modifier shown by the game or one that could explain the pasted lines.</summary>
public record ItemAffix(string Name, string Side, int Tier, int TierCount, int BestTier, AffixLine[] Lines);

/// <summary>The part of a modifier that contributes to a line of the copy.</summary>
public record AffixLine(int Index, ModifierRoll[] Rolls);

/// <summary>An explicit line from the copy, with only the markers visible in the copy.</summary>
public record CopiedModifierLine(int Index, string Text, string Marks);

/// <summary>How many slots may be open on each side.</summary>
public record ModifierSlots(int LeastPrefixes, int MostPrefixes, int LeastSuffixes, int MostSuffixes, string LockedBy);

/// <summary>An alternative set of modifiers in addition to those all explanations share.</summary>
public record AffixExplanation(ItemAffix[] Affixes);

/// <summary>An explanation of a copied item's modifiers and room, with the ordinary pool for its base.</summary>
public record ModifierAnswer(string Name, ModifierBase? Base, int ItemLevel, string Status, string DataDate,
    CopiedModifierLine[] Lines, ItemAffix[] Common, AffixExplanation[] Alternatives, ModifierSlots? Slots,
    string[] PrefixGroupsToExclude, string[] SuffixGroupsToExclude, string[] PossibleGroups, RollableModifier[] Families);

/// <summary>Reads pasted gear using the bundled snapshot. Nothing depends on play history.</summary>
public static class ModifierReader
{
    /// <summary>Explains an item, including its remaining ordinary roll pool.</summary>
    public static ModifierAnswer Read(string? text) => Read(text, out _);

    internal static ModifierAnswer Read(string? text, out int work)
    {
        work = 0;
        var catalog = ModifierCatalog.Current;
        var item = ItemText.Parse(text);
        var answer = new ModifierAnswer(item?.Name ?? string.Empty, null, item?.Level ?? 0, "notCopied", catalog.Date, [], [], [], null, [], [], [], []);
        if (item is null)
            return answer;
        if (item.Class.Contains("Jewel", StringComparison.OrdinalIgnoreCase) || item.Class.Contains("Waystone", StringComparison.OrdinalIgnoreCase))
            return answer with { Status = "otherDomain" };
        if (item.Rarity is not ("Rare" or "Magic") || item.Lines.Any(ItemReading.IsUnidentified))
            return answer with { Status = item.Lines.Any(ItemReading.IsUnidentified) ? "unidentified" : "notRareOrMagic" };

        var equipment = catalog.Find(item);
        var tiers = equipment is null ? [] : catalog.For(equipment);
        var lines = ModifierCopy.Read(text!, item);
        var slots = item.Rarity == "Rare" ? 3 : 1;
        var locked = item.Lines.Contains("Corrupted") ? "corrupted" : item.Lines.Contains("Mirrored") ? "mirrored" : string.Empty;
        answer = answer with
        {
            Base = equipment?.Choice,
            Lines = [.. lines.Select(line => new CopiedModifierLine(line.Index, line.Line.Text, line.Line.Marks))],
            Slots = Open(slots, locked)
        };
        if (lines.Any(HasHeader))
            answer = Detailed(answer, tiers, lines, slots, locked);
        else if (equipment is not null)
            answer = Inferred(answer, tiers, lines, slots, locked, out work);
        else
            return answer with { Status = "unknownBase" };

        return answer with { Families = Families(tiers, answer.ItemLevel, answer.Slots!, answer.PrefixGroupsToExclude, answer.SuffixGroupsToExclude, answer.PossibleGroups) };
    }

    static bool HasHeader(Copied line) => line.Group >= 0 && line.Line.Kind is ItemLineKind.Prefix or ItemLineKind.Suffix;

    static ModifierAnswer Detailed(ModifierAnswer answer, Tier[] tiers, Copied[] lines, int slots, string locked)
    {
        var matches = lines.Where(HasHeader).GroupBy(line => line.Group).Select(group => FromHeader(tiers, [.. group], answer.ItemLevel)).ToArray();
        var common = matches.Select(match => match.Affix).ToArray();
        string[] groups = [.. matches.SelectMany(match => match.Groups).Distinct(StringComparer.Ordinal)];
        var missing = lines.Any(line => !HasHeader(line));
        var status = missing ? "unexplained" : answer.Base is null ? "unknownBase" : matches.Any(match => match.Groups.Length == 0) ? "partial" : "read";
        return answer with
        {
            Status = status,
            Common = common,
            PrefixGroupsToExclude = groups,
            SuffixGroupsToExclude = groups,
            Slots = Open(slots, locked, common, missing)
        };
    }

    static (ItemAffix Affix, string[] Groups) FromHeader(Tier[] tiers, Copied[] group, int level)
    {
        var first = group[0].Line;
        var side = first.Kind == ItemLineKind.Prefix ? "prefix" : "suffix";
        var candidates = tiers.Where(tier => tier.Entry.Side == side && tier.Entry.Name.Equals(first.Modifier, StringComparison.OrdinalIgnoreCase))
            .Select(tier => (Tier: tier, At: Align(tier, group))).Where(match => match.At.Length == group.Length).ToArray();
        var matchingTier = candidates.Where(match => match.Tier.Number == first.Tier).ToArray();
        var (matched, at) = candidates.Length == 1 ? candidates[0] : matchingTier.Length == 1 ? matchingTier[0] : (null, []);
        if (matched is not null)
        {
            var affix = Describe(tiers, matched, at, group, level, first.Tier, _ => true);
            return (affix, matched.Entry.Groups);
        }
        var copied = group.Select(line => Ranges(line, null, true)).ToArray();
        return (new(first.Modifier, side, first.Tier, 0, 0, copied), []);
    }

    static int[] Align(Tier tier, Copied[] group)
    {
        if (tier.Entry.Lines.Length != group.Length)
            return [];
        var used = new HashSet<int>();
        var at = new int[group.Length];
        for (var index = 0; index < at.Length; index++)
        {
            var template = tier.Entry.Lines[index];
            at[index] = Array.FindIndex(group, line => !used.Contains(Array.IndexOf(group, line)) &&
                template.Stat.Equals(line.Line.Stat, StringComparison.OrdinalIgnoreCase) && template.Ranges.Length == line.Line.Numbers.Length);
            if (at[index] < 0)
                return [];
            used.Add(at[index]);
        }
        return at;
    }

    static ModifierAnswer Inferred(ModifierAnswer answer, Tier[] tiers, Copied[] lines, int slots, string locked, out int work)
    {
        Tier[] reachable = [.. tiers.Where(tier => answer.ItemLevel <= 0 || tier.Entry.Level <= answer.ItemLevel)];
        var result = new AffixSearch(lines, slots).Find(reachable);
        work = result.Work;
        var odd = 0;
        if (result.Answers.Length == 0)
        {
            if (result.Limited || WithoutOddLines(reachable, lines, slots) is not { } rest)
                return answer with { Status = result.Limited ? "searchLimit" : "unexplained" };
            odd = lines.Length - rest.Lines.Length;
            (lines, result) = rest;
        }

        var all = result.Answers.Select(explanation => explanation.Select(placed => placed.Id).ToHashSet()).ToArray();
        var shared = all[0].Where(id => all.All(set => set.Contains(id))).ToHashSet();
        ItemAffix DescribePlacement(AffixSearch.Placed placed, AffixSearch.Placed[] explanation) =>
            Describe(tiers, placed.Tier, placed.At, lines, answer.ItemLevel, 0, index => explanation.Count(other => other.At.Contains(index)) == 1);
        var common = result.Answers[0].Where(placed => shared.Contains(placed.Id)).Select(placed =>
            Describe(tiers, placed.Tier, placed.At, lines, answer.ItemLevel, 0,
                index => result.Answers.All(explanation => explanation.Count(other => other.At.Contains(index)) == 1))).ToArray();
        var options = result.Answers.Select(explanation => explanation.Where(placed => !shared.Contains(placed.Id))
            .Select(placed => DescribePlacement(placed, explanation)).ToArray()).ToArray();
        var groups = result.Answers.Select(explanation => explanation.SelectMany(placed => placed.Tier.Entry.Groups).ToHashSet()).ToArray();
        string[] Exclude(string side)
        {
            var withRoom = groups.Where((_, index) => result.Answers[index].Count(placed => placed.Tier.Entry.Side == side) < slots).ToArray();
            return withRoom.Length == 0 ? [] : [.. withRoom[0].Where(group => withRoom.All(set => set.Contains(group)))];
        }
        return answer with
        {
            Status = odd > 0 ? "outside" : options.Length > 1 ? "ambiguous" : answer.ItemLevel > 0 ? "inferred" : "noItemLevel",
            Common = common,
            Alternatives = options.Length > 1 ? [.. options.Select(option => new AffixExplanation(option))] : [],
            PrefixGroupsToExclude = Exclude("prefix"),
            SuffixGroupsToExclude = Exclude("suffix"),
            PossibleGroups = [.. groups.SelectMany(set => set).Distinct()],
            Slots = Open(slots, locked, result.Answers.Select(explanation => explanation.Select(placed => placed.Tier.Entry.Side)), odd)
        };
    }

    // A special modifier, such as a desecrated one, is not in the ordinary pool and would hide the tiers of every other line.
    // Leave out one line, or else two, but only when a single choice of lines makes the rest fit.
    static (Copied[] Lines, AffixSearch.Result Result)? WithoutOddLines(Tier[] tiers, Copied[] lines, int slots)
    {
        const int MostLines = 8;
        if (lines.Length > MostLines)
            return null;
        var single = Enumerable.Range(0, lines.Length).Select(one => new[] { one });
        var pairs = single.SelectMany(one => Enumerable.Range(one[0] + 1, lines.Length - one[0] - 1).Select(two => new[] { one[0], two }));
        foreach (var choices in new[] { single, pairs })
        {
            var fits = new List<(Copied[] Lines, AffixSearch.Result Result)>();
            foreach (var odd in choices.Where(choice => choice.Length < lines.Length))
            {
                Copied[] rest = [.. lines.Where((_, index) => !odd.Contains(index))];
                var result = new AffixSearch(rest, slots).Find(tiers);
                if (result.Limited)
                    return null;

                // The line left out is a modifier too, so it needs a slot.
                var answers = result.Answers.Where(explanation => explanation.Length < slots * 2).ToArray();
                if (answers.Length > 0)
                    fits.Add((rest, result with { Answers = answers }));
            }
            if (fits.Count > 0)
                return fits.Count == 1 ? fits[0] : null;
        }
        return null;
    }

    static ItemAffix Describe(Tier[] tiers, Tier tier, int[] at, Copied[] lines, int level, int copiedTier, Func<int, bool> separate)
    {
        var best = level > 0 ? tiers.Where(other => other.Entry.Family == tier.Entry.Family && other.Entry.Side == tier.Entry.Side && other.Entry.Level <= level)
            .Select(other => other.Number).DefaultIfEmpty().Min() : 0;
        var actual = copiedTier > 0 ? copiedTier : tier.Number;
        return new(tier.Entry.Name, tier.Entry.Side, actual, actual > tier.Count ? 0 : tier.Count, best,
            [.. at.Select((index, part) => Ranges(lines[index], tier.Entry.Lines[part], separate(index)))]);
    }

    static AffixLine Ranges(Copied copied, Template? template, bool separate)
    {
        return new(copied.Index, [.. copied.Line.Numbers.Select((number, index) =>
        {
            var range = copied.Ranges[index] ?? template?.Ranges[index];
            // The parser uses a negative increase to match reductions; show the roll in the copied wording.
            if (index == 0 && copied.Line.Text.Contains("% reduced ", StringComparison.Ordinal) && copied.Line.Stat.StartsWith("#% increased ", StringComparison.Ordinal))
            {
                number = -number;
                if (range is { } reduced)
                    range = new Interval(-reduced.High, -reduced.Low);
            }
            var percent = separate && range is { } span && span.High > span.Low && span.Includes(number)
                ? (double?)Math.Round(100 * (number - span.Low) / (span.High - span.Low)) : null;
            return new ModifierRoll(range?.Words ?? string.Empty, separate && double.IsFinite(number) ? number : null, percent);
        })]);
    }

    static ModifierSlots Open(int slots, string locked, ItemAffix[]? known = null, bool partial = true)
    {
        var prefixes = slots - (known?.Count(affix => affix.Side == "prefix") ?? 0);
        var suffixes = slots - (known?.Count(affix => affix.Side == "suffix") ?? 0);
        return locked.Length > 0 ? new(0, 0, 0, 0, locked) :
            new(partial ? 0 : Math.Max(0, prefixes), Math.Max(0, prefixes), partial ? 0 : Math.Max(0, suffixes), Math.Max(0, suffixes), string.Empty);
    }

    static ModifierSlots Open(int slots, string locked, IEnumerable<IEnumerable<string>> explanations, int odd)
    {
        var room = explanations.Select(explanation => (Prefixes: slots - explanation.Count(side => side == "prefix"),
            Suffixes: slots - explanation.Count(side => side == "suffix"))).ToArray();
        return locked.Length > 0 ? new(0, 0, 0, 0, locked) :
            new(Math.Max(0, room.Min(one => one.Prefixes) - odd), room.Max(one => one.Prefixes), Math.Max(0, room.Min(one => one.Suffixes) - odd), room.Max(one => one.Suffixes), string.Empty);
    }

    internal static RollableModifier[] Families(Tier[] tiers, int level, ModifierSlots slots, string[] blockedPrefixes, string[] blockedSuffixes, string[] possible)
    {
        if (level <= 0)
            return [];
        return [.. tiers.Where(tier => (tier.Entry.Side == "prefix" ? slots.MostPrefixes : slots.MostSuffixes) > 0 && !tier.Entry.Groups.Intersect(tier.Entry.Side == "prefix" ? blockedPrefixes : blockedSuffixes).Any())
            .GroupBy(tier => (tier.Entry.Side, tier.Entry.Family)).Select(family =>
            {
                var best = family.FirstOrDefault(tier => tier.Entry.Level <= level);
                if (best is null)
                    return null;
                var next = family.Where(tier => tier.Entry.Level > level && tier.Number < best.Number).Select(tier => tier.Entry.Level).DefaultIfEmpty().Min();
                return new RollableModifier($"{best.Entry.Side}:{best.Entry.Family}", best.Entry.Side, best.Entry.Text, best.Number, best.Count, next,
                    best.Entry.Groups.Intersect(possible).Any());
            }).OfType<RollableModifier>().OrderBy(row => row.Words, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Id, StringComparer.Ordinal)];
    }
}
