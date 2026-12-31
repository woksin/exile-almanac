using ExileAlmanac.Journal.Areas;

namespace ExileAlmanac.Campaign.Levelling.Noting;

/// <summary>Notes something about an area for every character that comes there. Noting again replaces the earlier note.</summary>
/// <param name="AreaCode">The area.</param>
/// <param name="Note">What to remember.</param>
[Command]
public record NoteArea(AreaCode AreaCode, string Note)
{
    public AreaNoted Handle(TimeProvider clock) => new(Note.Trim(), clock.GetUtcNow());
}

public class NoteAreaValidator : CommandValidator<NoteArea>
{
    public NoteAreaValidator()
    {
        RuleFor(command => command.AreaCode).Must(code => AreaCatalog.All.Any(area => area.Code == code)).WithMessage("The almanac does not know this area.");
        RuleFor(command => command.Note).NotEmpty().WithMessage("Write a note first, or remove the one that is there.")
            .MaximumLength(500).WithMessage("Use at most 500 characters.");
    }
}

[EventType("area-noted")]
public record AreaNoted(string Note, DateTimeOffset NotedAt);
