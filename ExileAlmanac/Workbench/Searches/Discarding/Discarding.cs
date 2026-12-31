using ExileAlmanac.Workbench.Searches.Listing;

namespace ExileAlmanac.Workbench.Searches.Discarding;

/// <summary>Removes a saved search.</summary>
/// <param name="SearchId">The search.</param>
[Command]
public record DiscardSearch(SearchId SearchId)
{
    public Result<SearchDiscarded, ValidationResult> Handle(SavedSearch? search) => search is not null
        ? new SearchDiscarded()
        : ValidationResult.Error("This search was already removed.", [nameof(SearchId)]);
}

[EventType("search-discarded")]
public record SearchDiscarded;
