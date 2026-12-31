using ExileAlmanac.Vault.Savings.Finishing;
using ExileAlmanac.Vault.Savings.GivingUp;
using ExileAlmanac.Vault.Savings.Starting;

namespace ExileAlmanac.Vault.Savings.Listing;

/// <summary>What became of a goal. Having enough is not a state: it depends on today's prices.</summary>
public enum SavingState
{
    Unknown = 0,
    Underway = 1,
    Finished = 2,
    GivenUp = 3
}

/// <summary>Something the player saves for, or did.</summary>
/// <param name="Id">The goal.</param>
/// <param name="League">The league.</param>
/// <param name="ItemId">The priced item, or empty for a plain sum.</param>
/// <param name="Name">The item's name, or what the sum is for.</param>
/// <param name="Count">How many; 1 for a plain sum.</param>
/// <param name="DivineEach">What one cost when it started, or the sum.</param>
/// <param name="Only">The items in the vault that count, or empty when everything counted does.</param>
/// <param name="SavedDivine">What the last count was worth when it started, if there was one.</param>
/// <param name="State">What became of it.</param>
/// <param name="StartedAt">When it started.</param>
/// <param name="ClosedAt">When it was bought or given up.</param>
/// <param name="PaidDivine">What was paid, when the player said so.</param>
[ReadModel]
public record Saving(
    SavingId Id, string League, string ItemId, string Name, int Count, double DivineEach, SavedItem[] Only, double? SavedDivine,
    SavingState State, DateTimeOffset StartedAt, DateTimeOffset? ClosedAt, double? PaidDivine)
{
    /// <summary>The goals in a league that are over, the latest first.</summary>
    /// <param name="league">The league.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The goals, again after every change.</returns>
    public static ISubject<IEnumerable<Saving>> ClosedInLeague(string league, IReadModels models) =>
        models.Observe<Saving>().Select(savings => (IEnumerable<Saving>)[.. savings.Where(saving => saving.League == league && saving.State != SavingState.Underway)
            .OrderByDescending(saving => saving.ClosedAt)]).AsLiveQuery();

    public static Saving Reduce(SavingStarted started, Saving? current, EventContext context) => new(
        Guid.Parse(context.EventSourceId.Value), started.League, started.ItemId, started.Name, started.Count, started.DivineEach, started.Only, started.SavedDivine,
        SavingState.Underway, started.StartedAt, null, null);

    public static Saving? Reduce(SavingFinished finished, Saving? current) =>
        current is null ? null : current with { State = SavingState.Finished, ClosedAt = finished.FinishedAt, PaidDivine = finished.PaidDivine };

    public static Saving? Reduce(SavingGivenUp givenUp, Saving? current) =>
        current is null ? null : current with { State = SavingState.GivenUp, ClosedAt = givenUp.GivenUpAt };
}
