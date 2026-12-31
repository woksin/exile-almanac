using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Journal.Plans.Foreseeing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Plans.Listing;

/// <summary>How far a step came.</summary>
/// <param name="Kind">What it asks for.</param>
/// <param name="Target">How many maps, or which level.</param>
/// <param name="Name">The strategy, the area or the player's own words; empty for any map and for a level.</param>
/// <param name="Done">Maps done; for other steps 1 when done.</param>
/// <param name="DoneAt">When it was done, or null.</param>
/// <param name="TickedByPlayer">Whether the player's word is what makes it done, not the log.</param>
public record StepProgress(PlanStepKind Kind, int Target, string Name, int Done, DateTimeOffset? DoneAt, bool TickedByPlayer);

/// <summary>A plan beside what was played.</summary>
/// <param name="Id">The plan.</param>
/// <param name="PlannedAt">When it was made.</param>
/// <param name="Current">Whether it still counts what is played.</param>
/// <param name="Minutes">How long the player had.</param>
/// <param name="Steps">How far each step came.</param>
/// <param name="Outlook">Whether it fitted, judged by play before the plan.</param>
/// <param name="SecondsPlayed">Time played under it.</param>
/// <param name="Deaths">Deaths under it.</param>
/// <param name="Levels">Levels gained under it.</param>
/// <param name="Rhythm">How long its own maps took.</param>
[ReadModel]
public record PlanProgress(
    Guid Id, DateTimeOffset PlannedAt, bool Current, int Minutes, StepProgress[] Steps, PlanOutlook Outlook, int SecondsPlayed, int Deaths, int Levels, MapRhythm Rhythm)
{
    /// <summary>Every plan, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The plans, again after every change.</returns>
    public static ISubject<IEnumerable<PlanProgress>> AllPlans(IReadModels models, TimeProvider clock) =>
        Timeline.Observe(models).CombineLatest(models.Observe<SessionPlan>(), models.Observe<RunNote>(), models.Observe<Strategy>(), models.Observe<TimeMark>(),
            (visits, plans, notes, strategies, marks) =>
            {
                Strategy[] known = [.. strategies];
                return Follow([.. plans], visits, [.. MapRun.Build(visits, notes, known, marks)], known, clock.GetUtcNow());
            }).AsLiveQuery();

    internal static IEnumerable<PlanProgress> Follow(SessionPlan[] plans, Visit[] visits, MapRun[] runs, Strategy[] strategies, DateTimeOffset now)
    {
        SessionPlan[] ordered = [.. plans.OrderByDescending(plan => plan.PlannedAt)];
        return [.. ordered.Select((plan, index) =>
        {
            // A plan covers play until it is closed, the next one is made, or it is too old to be the same evening.
            var end = new[] { plan.ClosedAt, index > 0 ? ordered[index - 1].PlannedAt : null, plan.PlannedAt.AddHours(SessionPlan.LongestHours) }.OfType<DateTimeOffset>().Min();
            var during = Between(visits, plan.PlannedAt, end);
            var before = Between(visits, DateTimeOffset.MinValue, plan.PlannedAt);
            MapRun[] own = [.. runs.Where(run => run.StartedAt >= plan.PlannedAt && run.StartedAt < end && run.IsDone()).OrderBy(run => run.StartedAt)];
            Visit[] entered = [.. visits.Where(visit => visit.EnteredAt >= plan.PlannedAt && visit.EnteredAt < end)];
            return new PlanProgress(
                plan.Id.Value, plan.PlannedAt, index == 0 && plan.ClosedAt is null && now < end, plan.Minutes,
                [.. plan.Steps.Select((step, place) => Measure(step, plan.Ticks.FirstOrDefault(tick => tick.Step == place), plan, own, during, entered, strategies))],
                PlanOutlook.Of(plan.Minutes, plan.Steps, before, [.. runs.Where(run => run.EndedAt <= plan.PlannedAt)]),
                (int)during.Sum(visit => visit.Duration.TotalSeconds), during.Sum(visit => visit.Deaths.Length), during.Sum(visit => visit.Levels.Length),
                MapRhythm.Of(own, runs, visits));
        })];
    }

    static StepProgress Measure(PlannedStep step, StepTick? tick, SessionPlan plan, MapRun[] runs, Visit[] during, Visit[] entered, Strategy[] strategies)
    {
        var maps = step.Kind == PlanStepKind.Maps ? CountedMaps(step, plan.Steps, runs) : [];
        DateTimeOffset? proven = step.Kind switch
        {
            PlanStepKind.Maps => maps.Length >= step.Number ? maps[step.Number - 1].EndedAt : null,

            // Exactly this level: a higher one is another character's.
            PlanStepKind.Level => during.SelectMany(visit => visit.Levels).FirstOrDefault(level => level.Level == step.Number)?.At,
            PlanStepKind.Area => entered.FirstOrDefault(visit => visit.Area.Name == step.Text)?.EnteredAt,
            _ => null
        };
        var name = step.Kind == PlanStepKind.Maps ? strategies.FirstOrDefault(strategy => strategy.Id.Value == step.StrategyId)?.Name ?? string.Empty : step.Text;
        var done = proven ?? tick?.At;
        return new(step.Kind, step.Number, name, step.Kind == PlanStepKind.Maps ? maps.Length : done is null ? 0 : 1, done, proven is null && tick is not null);
    }

    // A map counts towards the step that names its strategy first; only what is left over counts as any map.
    static MapRun[] CountedMaps(PlannedStep step, PlannedStep[] steps, MapRun[] runs)
    {
        if (step.StrategyId != Guid.Empty)
            return [.. runs.Where(run => run.StrategyId == step.StrategyId)];

        var claimed = steps.Where(other => other.Kind == PlanStepKind.Maps && other.StrategyId != Guid.Empty)
            .SelectMany(other => runs.Where(run => run.StrategyId == other.StrategyId).Take(other.Number)).Select(run => run.Id).ToHashSet();
        return [.. runs.Where(run => !claimed.Contains(run.Id))];
    }

    static Visit[] Between(Visit[] visits, DateTimeOffset from, DateTimeOffset to) =>
    [
        .. visits.Where(visit => visit.LeftAt >= from && visit.EnteredAt < to).Select(visit => visit with
        {
            EnteredAt = visit.EnteredAt > from ? visit.EnteredAt : from,
            LeftAt = visit.LeftAt < to ? visit.LeftAt : to,
            Deaths = [.. visit.Deaths.Where(at => at >= from && at < to)],
            Levels = [.. visit.Levels.Where(level => level.At >= from && level.At < to)],
            CharacterLevel = visit.Levels.FirstOrDefault(level => level.At >= to) is { } later ? later.Level - 1 : visit.CharacterLevel
        })
    ];
}
