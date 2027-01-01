using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Gear.Reading;
using ExileAlmanac.Gear.Worn;

namespace ExileAlmanac.Gear.Mixing;

/// <summary>A notebook piece that can be part of a mix.</summary>
public record MixPiece(Guid Id, string Name, string WornBy);

/// <summary>One slot to change, with no piece before when the slot was empty.</summary>
public record MixSwap(GearSlot Slot, MixPiece? Before, MixPiece After);

/// <summary>One goal and what the almanac can add up for it.</summary>
public record MixStat(GearStat Stat, double? Minimum, double Before, double After, double? MaximumBefore, double? MaximumAfter, double ShortBy);

/// <summary>One distinct way to change the character's gear.</summary>
public record MixOption(MixSwap[] Swaps, MixStat[] Stats, string[] RequirementsToCheck, double Missing);

/// <summary>Where to look for a piece that could help with the missed goals.</summary>
public record MixHelp(GearSlot Slot, string ItemClass, GearStat[] MissingStats);

/// <summary>What the notebook can offer for a character's gear goals, without changing anything.</summary>
[ReadModel]
public record GearMix(
    string Character, int Level, bool HasWornGear, bool GearOnlyResistances, bool SearchLimited,
    MixPiece[] SparePieces, MixStat[] Now, MixOption[] Options, MixHelp? SmallestHelp)
{
    /// <summary>Looks for swaps that meet the minimums, updating as the gear and notebook change.</summary>
    public static ISubject<GearMix> MixFor(
        string character, IReadModels models, double? fire = null, double? cold = null, double? lightning = null, double? chaos = null,
        double? life = null, double? energyShield = null, double? movementSpeed = null, string? locked = null, string? excluded = null,
        int? level = null, bool? includeOtherCharacters = null)
    {
        var goals = new MixGoals([fire, cold, lightning, chaos, life, energyShield, movementSpeed], level, includeOtherCharacters is true,
            [.. Parts(locked).Select(part => Enum.TryParse<GearSlot>(part, true, out var slot) ? slot : GearSlot.Unknown)],
            [.. Parts(excluded).Select(part => Guid.TryParse(part, out var id) ? id : Guid.Empty)]);
        return CharacterGear.Observe(models).CombineLatest(KeptItem.Observe(models), (gears, items) =>
            Make(gears.FirstOrDefault(gear => gear.Id == character), items, goals with { Characters = [.. gears.Select(gear => gear.Id)] })).AsLiveQuery();
    }

    internal static GearMix Make(CharacterGear? gear, KeptItem[] items, MixGoals goals, int workLimit = 300_000) =>
        gear is null ? new(string.Empty, 0, false, true, false, [], [], [], null) : new MixSearch(gear, items, goals, workLimit).Run();

    static string[] Parts(string? text) => (text ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

internal record MixGoals(double?[] Minimums, int? Level = null, bool IncludeOtherCharacters = false, GearSlot[]? Locked = null, Guid[]? Excluded = null, string[]? Characters = null);
