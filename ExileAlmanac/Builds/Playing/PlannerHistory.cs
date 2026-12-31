using ExileAlmanac.Builds.Listing;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Builds.Playing;

sealed class PlannerHistory(int[] levels, PlannerNotes notes)
{
    internal IEnumerable<PlannerRun<T>> LatestRuns<T>(Func<int, IEnumerable<T>> keys, int first, int last) where T : notnull
    {
        var runs = new Dictionary<T, PlannerRun<T>>();
        for (var index = first; index <= last; index++)
        {
            foreach (var key in keys(index).Distinct())
            {
                if (!runs.TryGetValue(key, out var previous))
                    runs[key] = new(key, index, index);
                else if (previous.Last == index - 1)
                    runs[key] = previous with { Last = index };
                else
                {
                    notes.EarlierStretches++;
                    runs[key] = new(key, index, index);
                }
            }
        }
        return runs.Values;
    }

    internal int[]? Interval<T>(PlannerRun<T> run, int first, int last)
    {
        // If it is always present (within its parent skill for supports), it needs no range.
        if (run.First == first && run.Last == last)
            return null;
        var from = levels[run.First];
        var to = run.Last + 1 == levels.Length ? 100 : levels[run.Last + 1];
        if (from >= 1 && to >= from && to <= 100)
            return [from, to];
        notes.UntimedEntries++;
        return null;
    }

    internal static int[] Levels(BuildVersion[] versions, Visit[] visits)
    {
        var gained = visits.Where(visit => visit.Character == versions[0].Character).SelectMany(visit => visit.Levels)
            .Where(level => level.Level is >= 1 and <= 100).OrderBy(level => level.At).ToArray();
        var next = 0;
        var level = 0;
        return [.. versions.Select(version =>
        {
            while (next < gained.Length && gained[next].At <= version.UsedFrom)
                level = gained[next++].Level;
            return level;
        })];
    }
}

sealed record PlannerRun<T>(T Key, int First, int Last);
