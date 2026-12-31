using ExileAlmanac.Vault.Items;
using ExileAlmanac.Workbench.Crafts.Finishing;
using ExileAlmanac.Workbench.Crafts.Spending;
using ExileAlmanac.Workbench.Crafts.Starting;

namespace ExileAlmanac.Workbench.Crafts.Listing;

/// <summary>Where a craft stands.</summary>
public enum CraftState
{
    Unknown = 0,
    Underway = 1,
    Finished = 2
}

/// <summary>Something used on a craft.</summary>
/// <param name="At">When.</param>
/// <param name="ItemId">What.</param>
/// <param name="Name">Its name.</param>
/// <param name="Count">How many.</param>
/// <param name="DivineEach">What one cost at that moment.</param>
/// <param name="Note">The player's note.</param>
public record CraftStep(DateTimeOffset At, string ItemId, string Name, int Count, double DivineEach, string Note);

/// <summary>A crafting project with what went into it.</summary>
/// <param name="Id">The project.</param>
/// <param name="League">The league.</param>
/// <param name="Goal">What the player is trying to make.</param>
/// <param name="Base">The base item, when it was pasted.</param>
/// <param name="BaseDivine">What the base cost.</param>
/// <param name="State">Where it stands.</param>
/// <param name="Steps">Everything used, oldest first.</param>
/// <param name="SpentDivine">The total cost, with the base.</param>
/// <param name="ResultDivine">What it turned out to be worth.</param>
/// <param name="Lesson">What to remember next time.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="FinishedAt">When it was finished.</param>
[ReadModel]
public record Craft(
    CraftId Id, string League, string Goal, ItemText? Base, double BaseDivine, CraftState State, CraftStep[] Steps, double SpentDivine, double ResultDivine, string Lesson,
    DateTimeOffset StartedAt, DateTimeOffset? FinishedAt)
{
    /// <summary>The crafts in a league: those underway first, then the latest finished.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The crafts, again after every change.</returns>
    public static ISubject<IEnumerable<Craft>> CraftsInLeague(string league, IReadModels models) =>
        models.Observe<Craft>().Select(crafts => (IEnumerable<Craft>)[.. crafts.Where(craft => craft.League == league)
            .OrderBy(craft => craft.State != CraftState.Underway).ThenByDescending(craft => craft.FinishedAt ?? craft.StartedAt)]).AsLiveQuery();

    public static Craft Reduce(CraftStarted started, Craft? current, EventContext context) => new(
        Guid.Parse(context.EventSourceId.Value), started.League, started.Goal, null, started.BaseDivine, CraftState.Underway, [], started.BaseDivine, 0, string.Empty, started.StartedAt, null);

    public static Craft? Reduce(CraftBaseChosen chosen, Craft? current) => current is null ? null : current with { Base = chosen.Item };

    public static Craft? Reduce(CraftMaterialSpent spent, Craft? current) => current is null ? null : current with
    {
        Steps = [.. current.Steps, new(spent.SpentAt, spent.ItemId, spent.Name, spent.Count, spent.DivineEach, spent.Note)],
        SpentDivine = current.SpentDivine + (spent.Count * spent.DivineEach)
    };

    public static Craft? Reduce(CraftFinished finished, Craft? current) => current is null ? null : current with
    {
        State = CraftState.Finished, ResultDivine = finished.ResultDivine, Lesson = finished.Lesson, FinishedAt = finished.FinishedAt
    };
}
