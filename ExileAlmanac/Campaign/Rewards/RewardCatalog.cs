using System.Text.Json;
using ExileAlmanac.Journal.Areas;

namespace ExileAlmanac.Campaign.Rewards;

internal record RewardBonus(string Name, int Amount, string Unit = "");

internal record RewardDefinition(
    string Id, int Act, string Area, string How, string? Gives, string[] Choices, bool Points, string[] PointsAlsoIn,
    RewardBonus[] Bonuses, RewardBonus[][]? ChoiceBonuses)
{
    internal string AreaName => AreaCatalog.Find(Area).Name;
    internal bool Allows(string? choice) => Choices.Length == 0 ? string.IsNullOrEmpty(choice) : Choices.Contains(choice);

    internal IEnumerable<RewardBonus> BonusesFor(string? choice)
    {
        var index = Array.IndexOf(Choices, choice);
        return index >= 0 && ChoiceBonuses is not null ? [.. Bonuses, .. ChoiceBonuses[index]] : Bonuses;
    }
}

/// <summary>Permanent rewards from Path of Exile 2 Quest data at https://poe2db.tw/us/Quest, read 2027-01-01.</summary>
internal static class RewardCatalog
{
    internal const string PassivePoints = "2 Passive Skill Points";
    internal const string WeaponSetPoints = "2 Weapon Set Passive Skill Points";

    internal static IReadOnlyList<RewardDefinition> All { get; } = Load();

    internal static RewardDefinition? Find(RewardId? id) => All.FirstOrDefault(reward => reward.Id == id?.Value);

    static RewardDefinition[] Load()
    {
        using var stream = typeof(RewardCatalog).Assembly.GetManifestResourceStream("ExileAlmanac.Campaign.Rewards.rewards.json")!;
        return JsonSerializer.Deserialize<RewardDefinition[]>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
