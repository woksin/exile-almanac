namespace ExileAlmanac.Workbench.Searches.Saving;

/// <summary>Saves a text to paste into the game's search boxes. Saving again under the same identity replaces it.</summary>
/// <param name="SearchId">The search.</param>
/// <param name="Name">What it finds.</param>
/// <param name="Text">The search text.</param>
[Command]
public record SaveSearch(SearchId SearchId, string Name, string Text)
{
    /// <summary>The longest text the game's search box takes.</summary>
    public const int MaximumLength = 250;

    public SearchSaved Handle(TimeProvider clock) => new(Name.Trim(), Text.Trim(), clock.GetUtcNow());
}

public class SaveSearchValidator : CommandValidator<SaveSearch>
{
    public SaveSearchValidator()
    {
        RuleFor(command => command.SearchId).NotNull().NotEqual(SearchId.NotSet);
        RuleFor(command => command.Name).NotEmpty().WithMessage("Give the search a name.").MaximumLength(80).WithMessage("Use at most 80 characters for the name.");
        RuleFor(command => command.Text).NotEmpty().WithMessage("Write a search text.").MaximumLength(SaveSearch.MaximumLength).WithMessage("The game's search box takes at most 250 characters.");
    }
}

[EventType("search-saved")]
public record SearchSaved(string Name, string Text, DateTimeOffset SavedAt);
