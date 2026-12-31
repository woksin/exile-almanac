namespace ExileAlmanac.Atlas.Drops.Maps;

/// <summary>Whether a map counts in the drop rates.</summary>
public enum DropRunStanding
{
    /// <summary>It was not logged from beginning to end.</summary>
    NotLogged = 0,

    /// <summary>The player is still in it, as far as the log tells.</summary>
    Underway = 1,

    /// <summary>The player left it out.</summary>
    LeftOut = 2,

    /// <summary>It counts.</summary>
    Counts = 3
}

/// <summary>A map as the drop log sees it.</summary>
/// <param name="Id">The run.</param>
/// <param name="AreaName">The map.</param>
/// <param name="StartedAt">When it was opened.</param>
/// <param name="EndedAt">When it was last left.</param>
/// <param name="StrategyId">The strategy that was running, or an empty identifier.</param>
/// <param name="Strategy">That strategy's name, or empty.</param>
/// <param name="Drops">How many drops are logged for it.</param>
/// <param name="Standing">Whether it counts.</param>
[ReadModel]
public record DropRun(string Id, string AreaName, DateTimeOffset StartedAt, DateTimeOffset EndedAt, Guid StrategyId, string Strategy, int Drops, DropRunStanding Standing)
{
    const int Shown = 60;

    /// <summary>The latest maps, the one a new drop goes to first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The maps, again after every change.</returns>
    public static ISubject<IEnumerable<DropRun>> LatestMaps(IReadModels models) =>
        DropBook.Observe(models).Select(book => (IEnumerable<DropRun>)[.. book.Runs.Take(Shown)]).AsLiveQuery();
}
