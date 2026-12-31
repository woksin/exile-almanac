using ExileAlmanac.Atlas.Runs.Listing;

namespace ExileAlmanac.Journal.Sessions.Debrief;

internal readonly record struct PlayWindow(DateTimeOffset Start, DateTimeOffset End);

public enum ComparedMeasure
{
    Duration,
    Deaths,
    MapTime,
    LevelTime
}

/// <summary>One difference from the player's earlier play. Time measures are in seconds.</summary>
public record PlayComparison(ComparedMeasure Measure, string Name, int Level, double Recorded, double Typical, int Sample, bool NewBest)
{
    internal const int MinimumSample = 3;
    internal const int SampleSize = 10;

    internal static PlayComparison[] Find(
        PlayTotals current, PlayTotals[] prior, IEnumerable<MapRun> runs, Visit[] visits, PlayWindow window)
    {
        var changes = new List<PlayComparison>();
        if (prior.Length >= MinimumSample)
        {
            AddDifference(changes, ComparedMeasure.Duration, current.Seconds, prior.Select(period => period.Seconds).ToArray(), 300);
            AddDifference(changes, ComparedMeasure.Deaths, current.Deaths, prior.Select(period => period.Deaths).ToArray(), 2);
        }

        var map = FastMap(runs, window.Start, window.End);
        if (map is not null)
            changes.Add(map);
        var level = SlowLevel(visits, window.Start, window.End);
        if (level is not null)
            changes.Add(level);
        return [.. changes];
    }

    static void AddDifference(List<PlayComparison> changes, ComparedMeasure measure, int recorded, int[] history, int minimumGap)
    {
        var normal = Median(history);
        if (Math.Abs(recorded - normal) >= Math.Max(minimumGap, normal * 0.25))
            changes.Add(new(measure, string.Empty, 0, recorded, normal, history.Length, false));
    }

    static PlayComparison? FastMap(IEnumerable<MapRun> runs, DateTimeOffset start, DateTimeOffset end)
    {
        var usable = runs.Where(run => run.Seconds > 0 && run.Character.Length > 0).ToArray();
        var earlier = usable.Where(run => run.StartedAt < start && run.EndedAt <= start)
            .ToLookup(run => (run.Character, run.AreaCode, run.AreaLevel));
        return usable.Where(run => run.StartedAt >= start && run.EndedAt <= end)
            .Select(run => CompareMap(run, earlier[(run.Character, run.AreaCode, run.AreaLevel)].ToArray()))
            .OfType<PlayComparison>().OrderByDescending(change => change.NewBest).ThenBy(change => change.Recorded / change.Typical).FirstOrDefault();
    }

    static PlayComparison? CompareMap(MapRun run, MapRun[] history)
    {
        if (history.Length < MinimumSample)
            return null;

        int[] sample = [.. history.Take(SampleSize).Select(previous => previous.Seconds)];
        var normal = Median(sample);
        var best = run.Seconds < history.Min(previous => previous.Seconds);
        return best || normal - run.Seconds >= Math.Max(15, normal * 0.25)
            ? new(ComparedMeasure.MapTime, run.AreaName, run.AreaLevel, run.Seconds, normal, sample.Length, best)
            : null;
    }

    static PlayComparison? SlowLevel(Visit[] visits, DateTimeOffset start, DateTimeOffset end) => visits
        .Where(visit => visit.EnteredAt <= end && !visit.CharacterAssumed && visit.Character.Length > 0)
        .GroupBy(visit => visit.Character)
        .SelectMany(character => CompareLevels(character.Key, LevelTimes(character, end), start))
        .OrderByDescending(change => change.Recorded / change.Typical).FirstOrDefault();

    static IEnumerable<PlayComparison> CompareLevels(string character, LevelTime[] levels, DateTimeOffset start)
    {
        int[] sample = [.. levels.Where(level => level.At < start).TakeLast(SampleSize).Select(level => level.Seconds)];
        if (sample.Length < MinimumSample)
            return [];

        var normal = Median(sample);
        return levels.Where(level => level.At >= start && level.Seconds - normal >= Math.Max(300, normal * 0.5))
            .Select(level => new PlayComparison(ComparedMeasure.LevelTime, character, level.Level, level.Seconds, normal, sample.Length, false));
    }

    static LevelTime[] LevelTimes(IEnumerable<Visit> visits, DateTimeOffset end)
    {
        var times = new List<LevelTime>();
        double played = 0;
        var previousLevel = 0;
        double previousTime = 0;
        foreach (var visit in visits)
        {
            foreach (var level in visit.Levels.Where(level => level.At <= end))
            {
                var at = played + (level.At - visit.EnteredAt).TotalSeconds;
                if (IsNextLevel(level.Level, previousLevel) && at - previousTime >= 1)
                    times.Add(new(level.Level, level.At, (int)(at - previousTime)));
                previousLevel = level.Level;
                previousTime = at;
            }
            played += visit.Duration.TotalSeconds;
        }
        return [.. times];
    }

    static bool IsNextLevel(int level, int previous) => previous > 0 && level == previous + 1;

    static double Median(int[] sample)
    {
        Array.Sort(sample);
        var middle = sample.Length / 2;
        return sample.Length % 2 == 0 ? (sample[middle - 1] + (double)sample[middle]) / 2 : sample[middle];
    }

    sealed record LevelTime(int Level, DateTimeOffset At, int Seconds);
}
