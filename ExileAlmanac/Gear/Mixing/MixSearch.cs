using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Resistances;
using ExileAlmanac.Gear.Worn;

namespace ExileAlmanac.Gear.Mixing;

/// <summary>Exact search over the useful kept pieces, up to a repeatable work limit.</summary>
internal sealed class MixSearch(CharacterGear gear, KeptItem[] items, MixGoals goals, int workLimit)
{
    static readonly GearStat[] _stats = [GearStat.FireResistance, GearStat.ColdResistance, GearStat.LightningResistance,
        GearStat.ChaosResistance, GearStat.Life, GearStat.EnergyShield, GearStat.MovementSpeed];
    static readonly GearStat[] _attributes = [GearStat.Strength, GearStat.Dexterity, GearStat.Intelligence];
    static readonly GearSlot[] _slots = [.. Enum.GetValues<GearSlot>().Where(slot => slot != GearSlot.Unknown)];

    const int Results = 5;
    readonly List<Found> _found = [];
    readonly GearSlot[] _unlocked = [.. _slots.Where(slot => slot is not (GearSlot.MainHand or GearSlot.OffHand) && !(goals.Locked?.Contains(slot) ?? false))];
    readonly int _level = Math.Max(0, goals.Level ?? gear.Level);
    readonly Goal[] _targets = [.. _stats.Select((stat, index) => new Goal(stat,
        goals.Minimums[index] is { } amount && double.IsFinite(amount) ? amount : index < 3 ? gear.Resistances[index].Maximum : null,
        ResistanceTotals.MaximumStat(stat), index < 4 ? gear.Resistances[index].FromElsewhere ?? 0 : 0))];
    int _steps;
    bool _limited;

    internal GearMix Run()
    {
        var worn = _slots.ToDictionary(slot => slot, slot => MixCandidate.From(gear.Worn.FirstOrDefault(item => item.Slot == slot)));
        var before = new double[MixCandidate.Count];
        foreach (var item in worn.Values)
            Add(before, item.Gives, before);
        var now = Stats(before, before);
        var spare = gear.Worn.Length == 0 ? [] : MixCandidate.Spares(items, gear, goals, _level, _unlocked).ToArray();
        if (gear.Worn.Length == 0)
            return Answer([], now, [], null);

        if (now.All(stat => stat.ShortBy == 0))
            return Answer([.. spare.Select(item => item.Piece!)], now, [new([], now, [], 0)], null);

        var changing = _unlocked.Select(slot => ChoicesFor(slot, worn[slot], spare)).Where(slot => slot.Pieces.Length > 1).ToArray();
        var fixedTotals = new double[MixCandidate.Count];
        foreach (var (_, item) in worn.Where(entry => changing.All(choices => choices.Slot != entry.Key)))
            Add(fixedTotals, item.Gives, fixedTotals);

        var bestRest = BestRest(changing);
        var sums = changing.Select(_ => new double[MixCandidate.Count]).Prepend(fixedTotals).ToArray();
        var picks = new MixCandidate[changing.Length];
        var search = new Route(changing, bestRest, sums, picks, before);
        var baseline = new MixOption([], now, [], now.Sum(stat => stat.ShortBy));
        _found.Add(new(baseline, (baseline.Missing, 0, -Health(before)), MixKey(search, [.. changing.Select(choice => choice.Worn)])));
        Look(search, 0, 0, []);

        var best = _found[0];
        var help = best.Option.Missing == 0 || _unlocked.Length == 0 ? null : Help(worn, best.Option, spare);
        var options = _found.Where(found => (found.Option.Missing == 0) == (best.Option.Missing == 0)).Select(found => found.Option).ToArray();
        return Answer([.. spare.Select(item => item.Piece!)], now, options, help);
    }

    GearMix Answer(MixPiece[] spare, MixStat[] now, MixOption[] options, MixHelp? help) =>
        new(gear.Id, _level, gear.Worn.Length > 0, gear.Resistances.Any(total => total.FromElsewhere is null), _limited, spare, now, options, help);

    Choices ChoicesFor(GearSlot slot, MixCandidate worn, MixCandidate[] spare)
    {
        var relevant = _targets.Where(target => target.Minimum.HasValue).SelectMany(target => new[] { target.Stat, target.Maximum })
            .Where(stat => stat != GearStat.Unknown).Distinct().ToArray();
        var kept = new List<MixCandidate> { worn };
        // Sorting by these same dimensions puts dominators first; stable ordering resolves equal pieces by notebook ID.
        var pool = spare.Where(candidate => candidate.Fits.Contains(slot))
            .OrderByDescending(candidate => relevant.Sum(stat => candidate.Gives[(int)stat]) + Health(candidate.Gives));
        foreach (var candidate in pool)
        {
            var better = 0;
            foreach (var one in kept)
            {
                if (!Step())
                    return new(slot, worn, [.. kept]);
                if (!Dominates(one, candidate, relevant))
                    continue;

                // Another ring may already use the first dominator. The worn piece is only offered in its own slot.
                better += one == worn ? candidate.Fits.Length : 1;
                if (better >= candidate.Fits.Length)
                    break;
            }
            if (better < candidate.Fits.Length)
                kept.Add(candidate);
        }
        return new(slot, worn, [.. kept]);
    }

    static bool Dominates(MixCandidate one, MixCandidate candidate, GearStat[] asked) =>
        Health(one.Gives) >= Health(candidate.Gives) && asked.All(stat => one.Gives[(int)stat] >= candidate.Gives[(int)stat]);

    void Look(Route route, int depth, int changes, HashSet<Guid> used)
    {
        if (!Step())
            return;
        var sums = route.Sums[depth];
        var rest = route.BestRest[depth];
        var lower = (Missing(sums, rest), changes, -(Health(sums) + Health(rest)));
        if (!CanPlace(lower))
            return;
        if (depth == route.Slots.Length)
        {
            if (changes > 0)
                Place(route, lower, sums);
            return;
        }

        var choices = route.Slots[depth];
        foreach (var candidate in choices.Pieces)
        {
            if (_limited)
                break;
            var id = candidate.Piece?.Id;
            if (id.HasValue && !used.Add(id.Value))
                continue;
            route.Picks[depth] = candidate;
            Add(sums, candidate.Gives, route.Sums[depth + 1]);
            Look(route, depth + 1, changes + (candidate == choices.Worn ? 0 : 1), used);
            if (id.HasValue)
                used.Remove(id.Value);
        }
    }

    void Place(Route route, (double Missing, int Changes, double NegativeHealth) rank, double[] totals)
    {
        var key = MixKey(route, route.Picks);
        var duplicate = _found.FindIndex(found => found.Key == key);
        if (duplicate >= 0 && rank.CompareTo(_found[duplicate].Rank) >= 0)
            return;

        int[] changed = [.. Enumerable.Range(0, route.Picks.Length).Where(index => route.Picks[index] != route.Slots[index].Worn)];
        if (CanUndo(route, changed, totals, rank.Missing))
            return;

        MixSwap[] swaps = [.. changed.Select(index => new MixSwap(route.Slots[index].Slot, route.Slots[index].Worn.Piece, route.Picks[index].Piece!))];
        var checks = _attributes.Any(stat => totals[(int)stat] != route.Before[(int)stat]) ? RequirementsToCheck(route) : [];
        var option = new MixOption(swaps, Stats(route.Before, totals), checks, rank.Missing);
        if (duplicate >= 0)
            _found.RemoveAt(duplicate);
        var index = _found.FindIndex(found => rank.CompareTo(found.Rank) < 0);
        _found.Insert(index < 0 ? _found.Count : index, new(option, rank, key));
        if (_found.Count > Results)
            _found.RemoveAt(Results);
    }

    // A mix is not another answer if putting back any subset of old pieces does just as well at the goals.
    bool CanUndo(Route route, ReadOnlySpan<int> changed, ReadOnlySpan<double> totals, double missing)
    {
        Span<double> restored = stackalloc double[MixCandidate.Count];
        for (var i = 0; i < changed.Length; i++)
        {
            if (!Step())
                return true;
            var index = changed[i];
            for (var stat = 0; stat < restored.Length; stat++)
                restored[stat] = totals[stat] - route.Picks[index].Gives[stat] + route.Slots[index].Worn.Gives[stat];
            if (Missing(restored, []) <= missing || CanUndo(route, changed[(i + 1)..], restored, missing))
                return true;
        }
        return false;
    }

    string[] RequirementsToCheck(Route route)
    {
        var picked = route.Slots.Select((choice, index) => (choice.Slot, Piece: route.Picks[index])).ToDictionary(one => one.Slot, one => one.Piece);
        return [.. _slots.Select(slot => picked.GetValueOrDefault(slot) ?? MixCandidate.From(gear.Worn.FirstOrDefault(item => item.Slot == slot)))
            .SelectMany(piece => piece.Requirements.Where(MixRequirements.HasAttributes).Select(line => $"{piece.Piece?.Name}: {line}"))];
    }

    MixHelp Help(Dictionary<GearSlot, MixCandidate> worn, MixOption best, MixCandidate[] spare)
    {
        var missing = best.Stats.Where(stat => stat.ShortBy > 0).Select(stat => stat.Stat).ToArray();
        var bestSlots = _unlocked.Select(slot => (Slot: slot, Pick: best.Swaps.FirstOrDefault(swap => swap.Slot == slot)?.After is { } after
            ? spare.First(piece => piece.Piece!.Id == after.Id) : worn[slot]));
        var weakest = bestSlots.OrderBy(one => missing.Count(stat => one.Pick.Gives[(int)stat] > 0)).First();
        var itemClass = weakest.Pick.Piece is null ? GearSlots.ClassFor(weakest.Slot) : weakest.Pick.ItemClass;
        return new(weakest.Slot, itemClass, missing);
    }

    MixStat[] Stats(double[] before, double[] after) => [.. _targets.Select(goal =>
    {
        if (goal.Maximum == GearStat.Unknown)
            return new MixStat(goal.Stat, goal.Minimum, before[(int)goal.Stat], after[(int)goal.Stat], null, null, goal.ShortBy(after, []));
        var original = gear.Resistances.First(total => total.Element == goal.Stat);
        var changed = ResistanceTotals.WithGear(original, after[(int)goal.Stat], after[(int)goal.Maximum]);
        return new MixStat(goal.Stat, goal.Minimum, Math.Min(original.Total, original.Maximum), Math.Min(changed.Total, changed.Maximum),
            original.Maximum, changed.Maximum, goal.ShortBy(after, []));
    })];

    bool CanPlace((double Missing, int Changes, double NegativeHealth) rank) =>
        !(_found[0].Rank.Missing == 0 && rank.Missing > 0) && (_found.Count < Results || rank.CompareTo(_found[^1].Rank) < 0);

    double Missing(ReadOnlySpan<double> values, ReadOnlySpan<double> rest)
    {
        var missing = 0d;
        foreach (var target in _targets)
            missing += target.ShortBy(values, rest);
        return missing;
    }

    bool Step()
    {
        _limited |= _steps >= workLimit;
        _steps++;
        return !_limited;
    }

    static double Health(double[] totals) => totals[(int)GearStat.Life] + totals[(int)GearStat.EnergyShield];

    static double[][] BestRest(Choices[] choices)
    {
        var rest = new double[choices.Length + 1][];
        rest[^1] = new double[MixCandidate.Count];
        for (var index = choices.Length - 1; index >= 0; index--)
        {
            rest[index] = new double[MixCandidate.Count];
            for (var stat = 0; stat < MixCandidate.Count; stat++)
                rest[index][stat] = rest[index + 1][stat] + choices[index].Pieces.Max(piece => piece.Gives[stat]);
        }
        return rest;
    }

    static void Add(double[] first, double[] second, double[] into)
    {
        for (var stat = 0; stat < into.Length; stat++)
            into[stat] = first[stat] + second[stat];
    }

    static string MixKey(Route route, MixCandidate[] picks)
    {
        // A pair of rings is the same suggestion even if left and right are reversed.
        var places = route.Slots.Select((choice, index) => (choice.Slot, Id: picks[index].Piece?.Id));
        var rings = places.Where(one => one.Slot is GearSlot.LeftRing or GearSlot.RightRing).Select(one => one.Id).Order();
        return string.Join('|', places.Where(one => one.Slot is not (GearSlot.LeftRing or GearSlot.RightRing)).Select(one => one.Id).Concat(rings));
    }

    sealed record Choices(GearSlot Slot, MixCandidate Worn, MixCandidate[] Pieces);
    sealed record Route(Choices[] Slots, double[][] BestRest, double[][] Sums, MixCandidate[] Picks, double[] Before);
    sealed record Found(MixOption Option, (double Missing, int Changes, double NegativeHealth) Rank, string Key);

    sealed record Goal(GearStat Stat, double? Minimum, GearStat Maximum, double Elsewhere)
    {
        internal double ShortBy(ReadOnlySpan<double> values, ReadOnlySpan<double> rest)
        {
            if (!Minimum.HasValue)
                return 0;
            var total = values[(int)Stat] + (rest.IsEmpty ? 0 : rest[(int)Stat]) + Elsewhere;
            if (Maximum != GearStat.Unknown)
                total = ResistanceTotals.Effective(total, values[(int)Maximum] + (rest.IsEmpty ? 0 : rest[(int)Maximum]));
            return Math.Max(0, Minimum.Value - total);
        }
    }
}
