using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Gear.Resistances.Panel;

/// <summary>Notes the resistances the character panel shows, with everything the character is wearing on.</summary>
/// <param name="Character">The character.</param>
/// <param name="Fire">Fire resistance, before the cap.</param>
/// <param name="Cold">Cold resistance, before the cap.</param>
/// <param name="Lightning">Lightning resistance, before the cap.</param>
/// <param name="Chaos">Chaos resistance, before the cap.</param>
[Command]
public record NotePanelResistances(CharacterName Character, double Fire, double Cold, double Lightning, double Chaos)
{
    public Result<PanelResistancesNoted, ValidationResult> Handle(ClaimedCharacter? claim, TimeProvider clock) => claim is { Released: false }
        ? new PanelResistancesNoted(Fire, Cold, Lightning, Chaos, clock.GetUtcNow())
        : ValidationResult.Error("This is not one of your characters.", [nameof(Character)]);
}

public class NotePanelResistancesValidator : CommandValidator<NotePanelResistances>
{
    const string Message = "A resistance must be between -500 and 500.";

    public NotePanelResistancesValidator()
    {
        RuleFor(command => command.Fire).InclusiveBetween(-500, 500).WithMessage(Message);
        RuleFor(command => command.Cold).InclusiveBetween(-500, 500).WithMessage(Message);
        RuleFor(command => command.Lightning).InclusiveBetween(-500, 500).WithMessage(Message);
        RuleFor(command => command.Chaos).InclusiveBetween(-500, 500).WithMessage(Message);
    }
}

[EventType("panel-resistances-noted")]
public record PanelResistancesNoted(double Fire, double Cold, double Lightning, double Chaos, DateTimeOffset NotedAt);
