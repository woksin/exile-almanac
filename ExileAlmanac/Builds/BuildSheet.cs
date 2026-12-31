using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Builds;

/// <summary>A gem in a group.</summary>
/// <param name="Name">The gem.</param>
/// <param name="Level">Its level, or 0 when the code does not say.</param>
/// <param name="Quality">Its quality.</param>
/// <param name="Enabled">Whether it is switched on in Path of Building.</param>
/// <param name="Support">Whether it is a support gem.</param>
public record LinkedGem(string Name, int Level, int Quality, bool Enabled, bool Support)
{
    /// <summary>The gem's game data ID, when read by this version of the almanac.</summary>
    public string? BaseItemId { get; init; }
}

/// <summary>Gems that are linked together.</summary>
/// <param name="Skill">What the group is about: its first gem that is not a support.</param>
/// <param name="Enabled">Whether the group is switched on in Path of Building.</param>
/// <param name="Gems">The gems, the skill included.</param>
public record GemGroup(string Skill, bool Enabled, LinkedGem[] Gems);

/// <summary>An item and where it is worn.</summary>
/// <param name="Slot">The slot as Path of Building names it, or the jewel socket.</param>
/// <param name="Item">The item.</param>
public record WornItem(string Slot, ItemText Item);

/// <summary>An allocated passive.</summary>
/// <param name="Id">The node's number in the passive tree.</param>
/// <param name="WeaponSet">The weapon set it is allocated for, or 0 for both.</param>
public record AllocatedPassive(int Id, int WeaponSet);

/// <summary>A number Path of Building worked out and wrote into the code. The almanac never recalculates it.</summary>
/// <param name="Name">Path of Building's own name for it, such as <c>TotalEHP</c>.</param>
/// <param name="Value">The number.</param>
public record PobStat(string Name, double Value);

/// <summary>What a Path of Building 2 code says about a character, for the sets that were active when it was made.</summary>
/// <param name="Level">The character's level.</param>
/// <param name="Class">The class.</param>
/// <param name="Ascendancy">The ascendancy, or empty.</param>
/// <param name="MainSkill">The skill Path of Building worked its damage numbers out for, or empty.</param>
/// <param name="Skills">The gem groups.</param>
/// <param name="Items">The items worn, jewels included.</param>
/// <param name="UnreadItems">How many worn items could not be read.</param>
/// <param name="TreeVersion">The passive tree's version. Numbers of passives are only comparable within one.</param>
/// <param name="Passives">Every allocated passive in the code, which includes where the class and ascendancy start.</param>
/// <param name="Notes">The notes written in Path of Building.</param>
/// <param name="Stats">Path of Building's own numbers.</param>
public record BuildSheet(
    int Level, string Class, string Ascendancy, string MainSkill, GemGroup[] Skills, WornItem[] Items, int UnreadItems,
    string TreeVersion, AllocatedPassive[] Passives, string Notes, PobStat[] Stats);
