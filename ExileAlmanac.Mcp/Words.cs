using System.Text.Json.Nodes;

namespace ExileAlmanac.Mcp;

/// <summary>
/// The almanac sends enums as numbers. These are their names in the words the app uses, listed in the order of the enum values.
/// </summary>
static class Words
{
    internal static readonly string[] AreaKind = ["Somewhere new", "Campaign", "Town", "Hideout", "Map", "Trial", "Endgame"];
    internal static readonly string[] BriefingKind = ["Unknown", "Price watch reached", "Capsule ready", "Fastest time", "Played", "Price moved", "Vault worth", "Waiting sales", "Open crafts"];
    internal static readonly string[] ChangeKind = ["Unknown", "Added", "Removed", "Changed"];
    internal static readonly string[] ComparedMeasure = ["Session length", "Deaths", "Map time", "Level time"];
    internal static readonly string[] CraftState = ["Unknown", "Underway", "Finished"];
    internal static readonly string[] DropScope = ["All logged maps", "Strategy", "Area"];
    internal static readonly string[] EstimateBasis = ["Unknown", "Your maps", "Your levels", "No history yet", "Already there", "Cannot be timed"];
    internal static readonly string[] GearSlot = ["Unknown", "Main hand", "Off hand", "Helmet", "Body armour", "Gloves", "Boots", "Belt", "Amulet", "Left ring", "Right ring"];
    internal static readonly string[] GearStat = ["Unknown", "Fire resistance", "Cold resistance", "Lightning resistance", "Chaos resistance",
        "Maximum fire resistance", "Maximum cold resistance", "Maximum lightning resistance", "Maximum chaos resistance", "Life", "Mana", "Energy shield",
        "Strength", "Dexterity", "Intelligence", "Movement speed"];
    internal static readonly string[] PlanFit = ["Unknown", "Fits", "Tight", "Too much"];
    internal static readonly string[] PlanStepKind = ["Unknown", "Run maps", "Reach a level", "Enter an area", "Something else"];
    internal static readonly string[] RateDifference = ["Too few maps to compare", "Not clear, chance alone could explain it", "More often", "Less often"];
    internal static readonly string[] SaleState = ["Unknown", "Offered", "Sold", "Withdrawn"];
    internal static readonly string[] SavingState = ["Unknown", "Underway", "Finished", "Given up"];

    /// <summary>Replaces an enum number in a row with its name. A value newer than this list stays a number.</summary>
    internal static JsonObject Say(this JsonObject row, string field, string[] names)
    {
        if (row[field] is JsonValue value && value.TryGetValue<int>(out var number) && number >= 0 && number < names.Length)
            row[field] = names[number];
        return row;
    }
    internal static readonly string[] StartKind = ["League", "Character"];
    internal static readonly string[] StartMeasure = ["Level", "Maps", "Deaths", "Campaign finished", "Vault worth"];
}
