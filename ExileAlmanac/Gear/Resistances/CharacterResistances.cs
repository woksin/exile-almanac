using ExileAlmanac.Gear.Resistances.Panel;
using ExileAlmanac.Gear.Resistances.Sources;
using ExileAlmanac.Journal.Characters;

namespace ExileAlmanac.Gear.Resistances;

/// <summary>What the player typed about a character's resistances at some time.</summary>
/// <param name="At">When.</param>
/// <param name="FromPanel">Whether the numbers are what the character panel showed; otherwise they are what comes from elsewhere than gear.</param>
/// <param name="Penalty">The campaign penalty as a positive number; 0 when read from the panel, which has it included.</param>
/// <param name="Fire">Fire resistance.</param>
/// <param name="Cold">Cold resistance.</param>
/// <param name="Lightning">Lightning resistance.</param>
/// <param name="Chaos">Chaos resistance.</param>
public record ResistanceNote(DateTimeOffset At, bool FromPanel, double Penalty, double Fire, double Cold, double Lightning, double Chaos);

/// <summary>Everything the player typed about a character's resistances.</summary>
/// <param name="Id">The character.</param>
/// <param name="Notes">The notes, oldest first.</param>
[ReadModel]
public record CharacterResistances(CharacterName Id, ResistanceNote[] Notes)
{
    public static CharacterResistances Reduce(PanelResistancesNoted noted, CharacterResistances? current, EventContext context) =>
        Add(current, context, new(noted.NotedAt, true, 0, noted.Fire, noted.Cold, noted.Lightning, noted.Chaos));

    public static CharacterResistances Reduce(ResistanceSourcesNoted noted, CharacterResistances? current, EventContext context) =>
        Add(current, context, new(noted.NotedAt, false, noted.Penalty, noted.Fire, noted.Cold, noted.Lightning, noted.Chaos));

    static CharacterResistances Add(CharacterResistances? current, EventContext context, ResistanceNote note) =>
        new(context.EventSourceId.Value, [.. current?.Notes ?? [], note]);
}
