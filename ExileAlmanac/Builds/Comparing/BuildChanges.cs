using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Builds.Comparing;

/// <summary>How something differs between two versions.</summary>
public enum ChangeKind
{
    Unknown = 0,
    Added = 1,
    Removed = 2,
    Changed = 3
}

/// <summary>A gem that stayed in its group with another level, quality or switch.</summary>
/// <param name="Before">As it was.</param>
/// <param name="After">As it became.</param>
public record GemChange(LinkedGem Before, LinkedGem After);

/// <summary>A gem group that differs.</summary>
/// <param name="Skill">The skill it is about.</param>
/// <param name="Kind">Whether the whole group came, went or changed.</param>
/// <param name="EnabledBefore">Whether it was switched on.</param>
/// <param name="EnabledAfter">Whether it is switched on.</param>
/// <param name="Added">Gems that came into it.</param>
/// <param name="Removed">Gems that left it.</param>
/// <param name="Changed">Gems that stayed but differ.</param>
public record SkillChange(string Skill, ChangeKind Kind, bool EnabledBefore, bool EnabledAfter, LinkedGem[] Added, LinkedGem[] Removed, GemChange[] Changed);

/// <summary>A line on an item that differs.</summary>
/// <param name="Before">The line before, or empty when it is new.</param>
/// <param name="After">The line after, or empty when it is gone.</param>
/// <param name="Difference">How much more it gives, when the line has one number.</param>
public record LineChange(string Before, string After, double? Difference);

/// <summary>A slot that holds another item, or the same one with other lines.</summary>
/// <param name="Slot">The slot.</param>
/// <param name="Before">The item before, if any.</param>
/// <param name="After">The item after, if any.</param>
/// <param name="Lines">What differs between the two.</param>
/// <param name="SameItem">Whether both have the same name and base.</param>
/// <param name="Highlights">The most notable stat differences on a replacement.</param>
public record ItemChange(string Slot, ItemText? Before, ItemText? After, LineChange[] Lines, bool SameItem, ItemStatChange[] Highlights);

/// <summary>A number of Path of Building's that moved.</summary>
/// <param name="Name">Path of Building's name for it.</param>
/// <param name="Before">The number before, or nothing when it was not written.</param>
/// <param name="After">The number after, or nothing when it is not written.</param>
public record StatChange(string Name, double? Before, double? After);

/// <summary>What changed from one version of a build to the next.</summary>
/// <param name="LevelBefore">The level before.</param>
/// <param name="ClassBefore">The class before.</param>
/// <param name="AscendancyBefore">The ascendancy before, or empty.</param>
/// <param name="MainSkillBefore">The skill the damage numbers were about before.</param>
/// <param name="Skills">Gem groups that differ.</param>
/// <param name="MostlyDifferent">Whether most gem groups only exist in one version.</param>
/// <param name="Items">Slots that differ.</param>
/// <param name="PassivesAdded">Numbers of the passives that were added.</param>
/// <param name="PassivesRemoved">Numbers of the passives that were removed.</param>
/// <param name="PassivesMoved">Numbers of the passives that count for another weapon set.</param>
/// <param name="OtherTree">Whether the two use different versions of the passive tree, so passives may differ without being changed.</param>
/// <param name="NotesChanged">Whether the notes in Path of Building differ.</param>
/// <param name="Stats">Path of Building's numbers that moved.</param>
public partial record BuildChanges(
    int LevelBefore, string ClassBefore, string AscendancyBefore, string MainSkillBefore, SkillChange[] Skills, bool MostlyDifferent, ItemChange[] Items,
    int[] PassivesAdded, int[] PassivesRemoved, int[] PassivesMoved, bool OtherTree, bool NotesChanged, StatChange[] Stats)
{
    // Which of these equal slots an item sits in changes nothing worth telling.
    static readonly string[] _interchangeable = ["Ring", "Charm", "Flask", "Jewel socket"];

    /// <summary>Compares two versions.</summary>
    /// <param name="before">The earlier one.</param>
    /// <param name="after">The later one.</param>
    /// <returns>What differs.</returns>
    public static BuildChanges Between(BuildSheet before, BuildSheet after)
    {
        var old = before.Passives.ToDictionary(passive => passive.Id, passive => passive.WeaponSet);
        var now = after.Passives.ToDictionary(passive => passive.Id, passive => passive.WeaponSet);
        var skills = CompareSkills(before.Skills, after.Skills).ToArray();
        var appeared = skills.Count(change => change.Kind == ChangeKind.Added);
        var disappeared = skills.Count(change => change.Kind == ChangeKind.Removed);
        var mostlyDifferent = appeared + disappeared > (before.Skills.Length + appeared) / 2;
        return new(
            before.Level, before.Class, before.Ascendancy, before.MainSkill, skills, mostlyDifferent, [.. CompareItems(before.Items, after.Items)],
            [.. now.Keys.Except(old.Keys)], [.. old.Keys.Except(now.Keys)], [.. now.Keys.Where(id => old.TryGetValue(id, out var set) && set != now[id])],
            before.TreeVersion != after.TreeVersion, before.Notes != after.Notes, [.. CompareStats(before.Stats, after.Stats)]);
    }

    static IEnumerable<SkillChange> CompareSkills(GemGroup[] before, GemGroup[] after)
    {
        // One skill can be in several groups, so pair the identical ones before looking for what changed.
        var gone = before.ToList();
        var other = after.Where(group => !TakeFirst(gone, old => old.Enabled == group.Enabled && old.Gems.Select(ComparableGem).SequenceEqual(group.Gems.Select(ComparableGem)), out _)).ToArray();
        foreach (var group in other)
        {
            if (!TakeFirst(gone, old => old.Skill == group.Skill, out var old))
            {
                yield return new(group.Skill, ChangeKind.Added, false, group.Enabled, group.Gems, [], []);
                continue;
            }

            var left = old!.Gems.ToList();
            var added = new List<LinkedGem>();
            var changed = new List<GemChange>();
            foreach (var gem in group.Gems)
            {
                if (!TakeFirst(left, candidate => candidate.Name == gem.Name, out var same))
                    added.Add(gem);
                else if (ComparableGem(same! with { Support = gem.Support }) != ComparableGem(gem))
                    changed.Add(new(same!, gem));
            }
            if (added.Count + left.Count + changed.Count > 0 || old.Enabled != group.Enabled)
                yield return new(group.Skill, ChangeKind.Changed, old.Enabled, group.Enabled, [.. added], [.. left], [.. changed]);
        }
        foreach (var group in gone)
            yield return new(group.Skill, ChangeKind.Removed, group.Enabled, false, [], group.Gems, []);
    }

    // The optional export ID is not a change to how the player uses this gem.
    static LinkedGem ComparableGem(LinkedGem gem) => gem with { BaseItemId = null };

    static IEnumerable<ItemChange> CompareItems(WornItem[] before, WornItem[] after)
    {
        var gone = before.ToList();
        var other = after.Where(worn => !TakeFirst(gone, old => old.Slot == worn.Slot && Same(old.Item, worn.Item), out _)).ToArray();
        other = [.. other.Where(worn => !TakeFirst(gone, old => Family(old.Slot) == Family(worn.Slot) && Same(old.Item, worn.Item), out _))];
        // Settle the slots that kept their name first, so an item in a third slot is not taken for a replacement.
        var pairs = other.Select(worn => (Now: worn, Old: TakeFirst(gone, old => old.Slot == worn.Slot, out var old) ? old : null)).ToArray();
        foreach (var (now, sameSlot) in pairs)
        {
            var old = sameSlot ?? (TakeFirst(gone, candidate => Family(candidate.Slot) == Family(now.Slot), out var kin) ? kin : null);
            var change = ItemInSlot(now.Slot, old?.Item, now.Item);
            if (!change.SameItem || change.Lines.Length > 0)
                yield return change;
        }
        foreach (var old in gone)
            yield return ItemInSlot(old.Slot, old.Item, null);
    }

    static ItemChange ItemInSlot(string slot, ItemText? before, ItemText? after)
    {
        var was = ShownLines(before).ToArray();
        var now = ShownLines(after).ToArray();
        var same = before is not null && after is not null && (before.Name, before.Base) == (after.Name, after.Base);
        return new(slot, before, after, CompareLines(was, now), same, same ? [] : ItemHighlights.Between(was, now));
    }

    static IEnumerable<string> ShownLines(ItemText? item) => (item?.Lines ?? []).Where(line =>
        !line.StartsWith("Requires:", StringComparison.Ordinal) && !line.StartsWith("Sockets:", StringComparison.Ordinal));

    static LineChange[] CompareLines(string[] before, string[] after)
    {
        var gone = before.ToList();
        string[] other = [.. after.Where(line => !gone.Remove(line))];
        LineChange[] changes = [.. other.Select(line => TakeFirst(gone, old => Shape(old) == Shape(line), out var old) ? new LineChange(old!, line, Difference(old!, line)) : new(string.Empty, line, null))];
        return [.. changes, .. gone.Select(line => new LineChange(line, string.Empty, null))];
    }

    // The code is written from decimal numbers worked out anew each time, so ignore what is only rounding.
    static IEnumerable<StatChange> CompareStats(PobStat[] before, PobStat[] after)
    {
        var old = before.ToDictionary(stat => stat.Name, stat => stat.Value);
        var now = after.ToDictionary(stat => stat.Name, stat => stat.Value);
        return now.Keys.Union(old.Keys)
            .Select(name => new StatChange(name, old.TryGetValue(name, out var was) ? was : null, now.TryGetValue(name, out var value) ? value : null))
            .Where(change => change is not { Before: { } from, After: { } to } || Math.Abs(to - from) > 1e-6 * Math.Max(1, Math.Max(Math.Abs(from), Math.Abs(to))));
    }

    static bool TakeFirst<T>(List<T> from, Predicate<T> wanted, out T? taken)
    {
        var index = from.FindIndex(wanted);
        taken = index < 0 ? default : from[index];
        if (index >= 0)
            from.RemoveAt(index);
        return index >= 0;
    }

    static bool Same(ItemText one, ItemText other) =>
        (one.Rarity, one.Name, one.Base, one.Level) == (other.Rarity, other.Name, other.Base, other.Level) && ShownLines(one).SequenceEqual(ShownLines(other));

    static string Family(string slot) => _interchangeable.FirstOrDefault(family => slot.StartsWith(family, StringComparison.Ordinal)) ?? slot;

    static string Shape(string line) => Number().Replace(line, "#");

    static double? Difference(string before, string after)
    {
        var old = Number().Matches(before);
        var now = Number().Matches(after);
        return old.Count == 1 && now.Count == 1
            ? Math.Round(double.Parse(now[0].Value, NumberStyles.Float, CultureInfo.InvariantCulture) - double.Parse(old[0].Value, NumberStyles.Float, CultureInfo.InvariantCulture), 4) : null;
    }

    // A dash between two numbers is a range, not a minus.
    [GeneratedRegex(@"(?<![\d.])[+-]?[0-9]+(?:\.[0-9]+)?")]
    private static partial Regex Number();
}
