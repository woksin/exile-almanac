using ExileAlmanac.Campaign.Levelling.Notes;

namespace ExileAlmanac.Campaign.Levelling.Removing;

/// <summary>Removes the note on an area.</summary>
/// <param name="AreaCode">The area.</param>
[Command]
public record RemoveAreaNote(AreaCode AreaCode)
{
    public Result<AreaNoteRemoved, ValidationResult> Handle(AreaNote? note) => note is not null
        ? new AreaNoteRemoved()
        : ValidationResult.Error("This area has no note to remove.", [nameof(AreaCode)]);
}

public class RemoveAreaNoteValidator : CommandValidator<RemoveAreaNote>
{
    public RemoveAreaNoteValidator() => RuleFor(command => command.AreaCode).NotNull();
}

[EventType("area-note-removed")]
public record AreaNoteRemoved;
