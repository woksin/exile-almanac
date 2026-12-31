using System.Globalization;
using System.Text.RegularExpressions;
using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Builds.Playing;

static partial class PlannerParts
{
    internal static PlannerVersion Read(BuildVersion version, string? ascendancy, PlannerNotes notes) => new(
        ReadPassives(version.Build.Passives, ascendancy, notes), ReadSkills(version, notes), ReadGear(version.Build, notes));

    static PlannerAllocation[] ReadPassives(AllocatedPassive[] passives, string? ascendancy, PlannerNotes notes)
    {
        var found = new List<PlannerAllocation>();
        foreach (var node in passives)
        {
            if (PlannerCatalog.Passive(node.Id) is not { } id || node.WeaponSet is < 0 or > 2)
                notes.PassivesLeftOut++;
            else if (PlannerCatalog.Owner(id) is { } owner && owner != ascendancy)
                notes.OtherAscendancyPassives++;
            else
                found.Add(new(id, node.WeaponSet));
        }
        return [.. found];
    }

    static IReadOnlyDictionary<string, string[]> ReadSkills(BuildVersion version, PlannerNotes notes)
    {
        // Old versions still have the full code even though their saved gem groups don't have IDs.
        var groups = version.Build.Skills;
        if (groups.Any(group => group.Gems.Any(gem => gem.BaseItemId is null)))
            groups = PobCode.Read(version.Code).Build?.Skills ?? groups;

        var skills = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var group in groups)
            AddGroup(group, skills, notes);
        return skills.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray(), StringComparer.Ordinal);
    }

    static void AddGroup(GemGroup group, Dictionary<string, HashSet<string>> skills, PlannerNotes notes)
    {
        var primary = group.Gems.FirstOrDefault(gem => !gem.Support && PlannerCatalog.GemKind(gem.BaseItemId) != "support");
        var mainId = primary?.BaseItemId;
        var mainKind = PlannerCatalog.GemKind(mainId);
        HashSet<string>? supports = null;
        if (mainKind == "active" && mainId is not null && !skills.TryGetValue(mainId, out supports))
            skills[mainId] = supports = new(StringComparer.Ordinal);

        foreach (var gem in group.Gems)
        {
            var kind = PlannerCatalog.GemKind(gem.BaseItemId);
            if (kind == "meta")
                notes.MetaGems++;
            else if (kind is null)
                notes.UnknownGems++;
            else if (supports is not null && kind == "support")
                supports.Add(gem.BaseItemId!);
            else if (!ReferenceEquals(gem, primary) || supports is null)
                notes.UnlinkedGems++;
        }
    }

    static PlannerGear[] ReadGear(BuildSheet sheet, PlannerNotes notes)
    {
        notes.GearLeftOut += sheet.UnreadItems;
        var gear = new List<PlannerGear>();
        foreach (var worn in sheet.Items)
        {
            if (PlannerCatalog.Inventory(worn.Slot) is { } slot)
                gear.Add(new(slot, GearText(worn.Item)));
            else
                notes.GearLeftOut++;
        }
        return [.. gear];
    }

    static string GearText(ItemText item)
    {
        var name = string.Join(", ", new[] { Clean(item.Name), Clean(item.Base) }.Where(part => part.Length > 0).Distinct());
        // This is a short hint, not an item score. Prefer useful item properties and prominent modifier lines.
        var lines = item.Lines.Select(Clean).Where(line => line.Length > 0 && !Boilerplate().IsMatch(line))
            .Distinct().OrderByDescending(line => Property().IsMatch(line)).ThenByDescending(Strength).Take(4);
        return string.Join('\n', new[] { name }.Concat(lines));
    }

    static double Strength(string line) => Number().Matches(line)
        .Select(number => double.TryParse(number.ValueSpan, CultureInfo.InvariantCulture, out var value) ? value : 0).DefaultIfEmpty().Max();

    internal static string Clean(string text) => Space().Replace(string.Concat(PobCode.Plain(text)
        .Select(letter => char.IsControl(letter) || letter is '<' or '>' or '{' or '}' ? ' ' : letter)), " ").Trim();

    [GeneratedRegex(@"^(?:Requires:|Sockets:|Quality:|Unidentified$|Corrupted$|Mirrored$)")]
    private static partial Regex Boilerplate();

    [GeneratedRegex(@"^(?:Physical Damage|Elemental Damage|Energy Shield|Armour|Evasion Rating|Spirit):")]
    private static partial Regex Property();

    [GeneratedRegex(@"[0-9]+(?:\.[0-9]+)?")]
    private static partial Regex Number();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}

sealed record PlannerVersion(PlannerAllocation[] Passives, IReadOnlyDictionary<string, string[]> Skills, PlannerGear[] Gear);
sealed record PlannerAllocation(string Id, int WeaponSet);
sealed record PlannerGear(string Slot, string Text);
