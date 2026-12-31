using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Gear.Resistances.Sources;

/// <summary>Notes the campaign penalty and what comes from elsewhere than gear, such as passives and quest rewards.</summary>
/// <param name="Character">The character.</param>
/// <param name="Penalty">The penalty on fire, cold and lightning, as a positive number.</param>
/// <param name="Fire">Fire resistance from elsewhere.</param>
/// <param name="Cold">Cold resistance from elsewhere.</param>
/// <param name="Lightning">Lightning resistance from elsewhere.</param>
/// <param name="Chaos">Chaos resistance from elsewhere.</param>
[Command]
public record NoteResistanceSources(CharacterName Character, double Penalty, double Fire, double Cold, double Lightning, double Chaos)
{
    public Result<ResistanceSourcesNoted, ValidationResult> Handle(ClaimedCharacter? claim, TimeProvider clock) => claim is { Released: false }
        ? new ResistanceSourcesNoted(Penalty, Fire, Cold, Lightning, Chaos, clock.GetUtcNow())
        : ValidationResult.Error("This is not one of your characters.", [nameof(Character)]);
}

public class NoteResistanceSourcesValidator : CommandValidator<NoteResistanceSources>
{
    const string Message = "A resistance must be between -500 and 500.";

    public NoteResistanceSourcesValidator()
    {
        RuleFor(command => command.Penalty).InclusiveBetween(0, 200).WithMessage("Type the penalty as a number between 0 and 200, without a minus.");
        RuleFor(command => command.Fire).InclusiveBetween(-500, 500).WithMessage(Message);
        RuleFor(command => command.Cold).InclusiveBetween(-500, 500).WithMessage(Message);
        RuleFor(command => command.Lightning).InclusiveBetween(-500, 500).WithMessage(Message);
        RuleFor(command => command.Chaos).InclusiveBetween(-500, 500).WithMessage(Message);
    }
}

[EventType("resistance-sources-noted")]
public record ResistanceSourcesNoted(double Penalty, double Fire, double Cold, double Lightning, double Chaos, DateTimeOffset NotedAt);
