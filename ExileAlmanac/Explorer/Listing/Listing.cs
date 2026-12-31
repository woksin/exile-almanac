using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Explorer.Listing;

/// <summary>One stay in one area, flat enough to sort and group by anything.</summary>
/// <param name="Id">The stay's position in the journal.</param>
/// <param name="AreaName">Where.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="Act">The act, or 0.</param>
/// <param name="AreaLevel">The monster level.</param>
/// <param name="Character">Who.</param>
/// <param name="CharacterLevel">The character's level, or 0 when not known.</param>
/// <param name="EnteredAt">When.</param>
/// <param name="Seconds">How long.</param>
/// <param name="Deaths">Deaths there.</param>
/// <param name="Levels">Levels gained there.</param>
[ReadModel]
public record ExploredVisit(
    string Id, string AreaName, AreaKind Kind, int Act, int AreaLevel, string Character, int CharacterLevel, DateTimeOffset EnteredAt, int Seconds, int Deaths, int Levels)
{
    const int Most = 5000;

    /// <summary>The latest stays outside towns and hideouts, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>At most 5,000 stays, again after every change.</returns>
    public static ISubject<IEnumerable<ExploredVisit>> ExploredVisits(IReadModels models) =>
        Timeline.Observe(models).Select(Flatten).AsLiveQuery();

    internal static IEnumerable<ExploredVisit> Flatten(Visit[] visits) =>
        [.. visits.Select((visit, index) => (visit, index)).Where(entry => entry.visit.Area.Kind is not (AreaKind.Town or AreaKind.Hideout)).TakeLast(Most).Reverse()
            .Select(entry => new ExploredVisit(
                entry.index.ToString(System.Globalization.CultureInfo.InvariantCulture), entry.visit.Area.Name, entry.visit.Area.Kind, entry.visit.Area.Act, entry.visit.AreaLevel,
                entry.visit.Character, entry.visit.CharacterLevel, entry.visit.EnteredAt, (int)entry.visit.Duration.TotalSeconds, entry.visit.Deaths.Length, entry.visit.Levels.Length))];
}
