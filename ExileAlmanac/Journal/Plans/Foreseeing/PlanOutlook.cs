using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Plans.Foreseeing;

/// <summary>Whether what can be timed fits in the time there is.</summary>
public enum PlanFit
{
    Unknown = 0,
    Fits = 1,
    Tight = 2,
    TooMuch = 3
}

/// <summary>What an estimate rests on, or why there is none.</summary>
public enum EstimateBasis
{
    Unknown = 0,
    OwnMaps = 1,
    OwnLevels = 2,
    NoHistory = 3,
    AlreadyThere = 4,
    CannotBeTimed = 5
}

/// <summary>How long the player's latest maps took.</summary>
/// <param name="Maps">How many maps this rests on.</param>
/// <param name="LowSeconds">Inside a map: a quarter were quicker than this.</param>
/// <param name="HighSeconds">Inside a map: a quarter were slower than this.</param>
/// <param name="EachSeconds">The middle time from one map to the next, stops in between included.</param>
public record MapRhythm(int Maps, int LowSeconds, int HighSeconds, int EachSeconds)
{
    const int Latest = 12;

    /// <summary>Measures the latest maps.</summary>
    /// <param name="runs">The runs to measure.</param>
    /// <param name="all">Every run, to know which map came next.</param>
    /// <param name="visits">The visits, to know which session a run belongs to.</param>
    /// <returns>The rhythm; without maps, all zeroes.</returns>
    internal static MapRhythm Of(IEnumerable<MapRun> runs, MapRun[] all, Visit[] visits)
    {
        MapRun[] latest = [.. runs.Where(run => run.IsDone()).OrderByDescending(run => run.StartedAt).Take(Latest)];
        if (latest.Length == 0)
            return new(0, 0, 0, 0);

        var sessions = visits.GroupBy(visit => visit.EnteredAt).ToDictionary(same => same.Key, same => same.First().SessionId);
        var starts = all.Select(run => run.StartedAt).Order().ToArray();
        int[] inside = [.. latest.Select(run => run.Seconds).Order()];
        var between = latest.Select(run => (run.StartedAt, Next: starts.FirstOrDefault(start => start > run.StartedAt)))
            .Where(pair => pair.Next != default && sessions.GetValueOrDefault(pair.StartedAt) == sessions.GetValueOrDefault(pair.Next))
            .Select(pair => (int)(pair.Next - pair.StartedAt).TotalSeconds);
        return new(latest.Length, inside[(inside.Length - 1) / 4], inside[inside.Length - 1 - ((inside.Length - 1) / 4)], TimeRules.Median(between) ?? TimeRules.Median(inside)!.Value);
    }
}

/// <summary>How long one step should take, from the player's own history.</summary>
/// <param name="Basis">What it rests on.</param>
/// <param name="Seconds">The expected time, or 0 without one.</param>
/// <param name="Maps">For maps, what they usually take.</param>
public record StepEstimate(EstimateBasis Basis, int Seconds, MapRhythm? Maps);

/// <summary>Whether a plan fits, judged only by how the player played before.</summary>
/// <param name="Fit">The verdict on what can be timed.</param>
/// <param name="Seconds">How long that should take. Levels come along with the maps, so the longer of the two counts, not both.</param>
/// <param name="Steps">The estimate for each step.</param>
public record PlanOutlook(PlanFit Fit, int Seconds, StepEstimate[] Steps)
{
    // Nobody's median is exact: within a tenth either way is called tight. The almanac's own margin.
    const double Margin = 0.1;

    /// <summary>Works out whether a plan fits.</summary>
    /// <param name="minutes">How long the player has.</param>
    /// <param name="steps">What they want.</param>
    /// <param name="visits">Earlier play.</param>
    /// <param name="runs">Earlier maps.</param>
    /// <returns>The outlook.</returns>
    internal static PlanOutlook Of(int minutes, PlannedStep[] steps, Visit[] visits, MapRun[] runs)
    {
        StepEstimate[] estimates = [.. steps.Select(step => step.Kind switch
        {
            PlanStepKind.Maps => ForMaps(step, visits, runs),
            PlanStepKind.Level => ForLevel(step.Number, visits),
            _ => new(EstimateBasis.CannotBeTimed, 0, null)
        })];
        var maps = estimates.Where(estimate => estimate.Basis == EstimateBasis.OwnMaps).Sum(estimate => (long)estimate.Seconds);
        var levels = estimates.Where(estimate => estimate.Basis == EstimateBasis.OwnLevels).Select(estimate => estimate.Seconds).DefaultIfEmpty().Max();
        var needed = (int)Math.Min(int.MaxValue, Math.Max(maps, levels));
        var share = needed / (60.0 * Math.Max(1, minutes));
        return new(needed == 0 ? PlanFit.Unknown : share <= 1 - Margin ? PlanFit.Fits : share <= 1 + Margin ? PlanFit.Tight : PlanFit.TooMuch, needed, estimates);
    }

    static StepEstimate ForMaps(PlannedStep step, Visit[] visits, MapRun[] runs)
    {
        var rhythm = MapRhythm.Of(runs.Where(run => step.StrategyId == Guid.Empty || run.StrategyId == step.StrategyId), runs, visits);
        return rhythm.Maps == 0 ? new(EstimateBasis.NoHistory, 0, null) : new(EstimateBasis.OwnMaps, step.Number * rhythm.EachSeconds, rhythm);
    }

    static StepEstimate ForLevel(int target, Visit[] visits)
    {
        var now = visits.LastOrDefault()?.CharacterLevel ?? 0;
        if (now >= target)
            return new(EstimateBasis.AlreadyThere, 0, null);

        var times = LevelTimes(visits);
        var medians = Enumerable.Range(now + 1, target - now).Select(level => TimeRules.Median(times[level])).ToArray();
        return now == 0 || medians.Any(median => median is null)
            ? new(EstimateBasis.NoHistory, 0, null)
            : new(EstimateBasis.OwnLevels, medians.Sum(median => median!.Value), null);
    }

    // The time played, by each character, between reaching one level and the next.
    static ILookup<int, int> LevelTimes(Visit[] visits)
    {
        var times = new List<(int Level, int Seconds)>();
        foreach (var character in visits.Where(visit => visit.Character.Length > 0).GroupBy(visit => visit.Character))
        {
            var played = TimeSpan.Zero;
            (int Level, TimeSpan At)? before = null;
            foreach (var visit in character)
            {
                foreach (var level in visit.Levels)
                {
                    var at = played + (level.At - visit.EnteredAt);
                    if (before is { } last && last.Level == level.Level - 1)
                        times.Add((level.Level, (int)(at - last.At).TotalSeconds));
                    before = (level.Level, at);
                }
                played += visit.Duration;
            }
        }
        return times.ToLookup(time => time.Level, time => time.Seconds);
    }
}

/// <summary>What a plan needs to know about a map run.</summary>
internal static class PlannedRuns
{
    /// <summary>Whether a run was played and left. A death does not make it less of a map.</summary>
    /// <param name="run">The run.</param>
    /// <returns><see langword="true"/> when it was.</returns>
    internal static bool IsDone(this MapRun run) => run.Standing is not (TimeStanding.Unfinished or TimeStanding.LeftAtOnce);
}
