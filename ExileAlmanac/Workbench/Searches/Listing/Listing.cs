using ExileAlmanac.Workbench.Searches.Discarding;
using ExileAlmanac.Workbench.Searches.Saving;

namespace ExileAlmanac.Workbench.Searches.Listing;

/// <summary>A search text the player saved.</summary>
/// <param name="Id">The search.</param>
/// <param name="Name">What it finds.</param>
/// <param name="Text">The text.</param>
[ReadModel]
public record SavedSearch(SearchId Id, string Name, string Text)
{
    /// <summary>Every saved search, by name.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The searches, again after every change.</returns>
    public static ISubject<IEnumerable<SavedSearch>> AllSearches(IReadModels models) =>
        models.Observe<SavedSearch>().Select(searches => (IEnumerable<SavedSearch>)[.. searches.OrderBy(search => search.Name, StringComparer.CurrentCultureIgnoreCase)]).AsLiveQuery();

    public static SavedSearch Reduce(SearchSaved saved, SavedSearch? current, EventContext context) => new(Guid.Parse(context.EventSourceId.Value), saved.Name, saved.Text);

    public static SavedSearch? Reduce(SearchDiscarded discarded, SavedSearch? current) => null;
}
