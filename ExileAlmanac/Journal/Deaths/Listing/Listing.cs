using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Deaths.Listing;

/// <summary>One death and its circumstances.</summary>
/// <param name="At">When.</param>
/// <param name="Character">Who.</param>
/// <param name="CharacterLevel">The character's level.</param>
/// <param name="AreaLevel">The area's monster level.</param>
/// <param name="SecondsIn">How long after entering.</param>
public record Death(DateTimeOffset At, string Character, int CharacterLevel, int AreaLevel, int SecondsIn);

/// <summary>An area that has killed the player, with how dangerous it has been.</summary>
/// <param name="Id">The area code.</param>
/// <param name="AreaName">The area.</param>
/// <param name="Kind">The kind of place.</param>
/// <param name="Act">The campaign act, or 0.</param>
/// <param name="Visits">How many times the area was entered.</param>
/// <param name="SecondsPlayed">Total time spent there.</param>
/// <param name="Deaths">Every death there, newest first.</param>
[ReadModel]
public record DeadlyArea(string Id, string AreaName, AreaKind Kind, int Act, int Visits, int SecondsPlayed, Death[] Deaths)
{
    /// <summary>Areas with at least one death, deadliest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The areas, again after every change.</returns>
    public static ISubject<IEnumerable<DeadlyArea>> DeadlyAreas(IReadModels models) =>
        Timeline.Observe(models).Select(Summarize).AsLiveQuery();

    internal static IEnumerable<DeadlyArea> Summarize(Visit[] visits) =>
        [.. visits.GroupBy(visit => visit.Area).Where(area => area.Any(visit => visit.Deaths.Length > 0))
            .Select(area => new DeadlyArea(
                area.Key.Code, area.Key.Name, area.Key.Kind, area.Key.Act, area.Count(), (int)area.Sum(visit => visit.Duration.TotalSeconds),
                [.. area.SelectMany(visit => visit.Deaths.Select(at => new Death(
                    at, visit.Character, visit.CharacterLevel, visit.AreaLevel, (int)(at - visit.EnteredAt).TotalSeconds))).OrderByDescending(death => death.At)]))
            .OrderByDescending(area => area.Deaths.Length).ThenBy(area => area.AreaName, StringComparer.Ordinal)];
}
