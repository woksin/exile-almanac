using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Recap.LookingBack;

/// <summary>Evenings of play, one a day.</summary>
static class Evenings
{
    public static DateTimeOffset Day(int day) => Play.Noon(1).AddDays(day - 1);

    /// <summary>Some minutes in town and then two hours in one map.</summary>
    public static Visit[] WithTown(int from, int days, Func<int, int> townMinutes) => [.. Enumerable.Range(from, days).SelectMany(day =>
    {
        var town = townMinutes(day);
        return new[] { Play.Stay(Play.Town, Day(day), town), Play.Stay(Play.Map, Day(day).AddMinutes(town), 120, session: Day(day)) };
    })];

    /// <summary>Maps one after the other, with a minute in town at the end.</summary>
    public static Visit[] WithMaps(int from, int days, params (Area Map, int Minutes)[] maps) => [.. Enumerable.Range(from, days).SelectMany(day =>
    {
        var at = Day(day);
        var stays = new List<Visit>();
        foreach (var (map, minutes) in maps)
        {
            stays.Add(Play.Stay(map, at, minutes, session: Day(day)));
            at = at.AddMinutes(minutes);
        }
        return stays.Append(Play.Stay(Play.Town, at, 1, session: Day(day)));
    })];
}
