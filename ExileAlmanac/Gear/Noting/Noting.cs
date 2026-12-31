using ExileAlmanac.Gear.Notebook;

namespace ExileAlmanac.Gear.Noting;

/// <summary>Writes a new note on an item.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Note">The note, or empty to clear it.</param>
[Command]
public record NoteItem(NotebookItemId ItemId, string Note)
{
    public Result<ItemNoted, ValidationResult> Handle(NotebookItem? item, TimeProvider clock) => item is { Discarded: false }
        ? new ItemNoted(Note.Trim(), clock.GetUtcNow())
        : ValidationResult.Error("This item is not in the notebook.", [nameof(ItemId)]);
}

public class NoteItemValidator : CommandValidator<NoteItem>
{
    public NoteItemValidator() => RuleFor(command => command.Note).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters.");
}

[EventType("item-noted")]
public record ItemNoted(string Note, DateTimeOffset NotedAt);
