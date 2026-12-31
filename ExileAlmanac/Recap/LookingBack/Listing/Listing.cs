using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Recap.LookingBack.Choosing;
using ExileAlmanac.Recap.LookingBack.Ending;
using ExileAlmanac.Recap.LookingBack.WritingDown;

namespace ExileAlmanac.Recap.LookingBack.Listing;

/// <summary>What the player wrote about a number that stood out.</summary>
/// <param name="Id">The thought.</param>
/// <param name="About">The number.</param>
/// <param name="Text">The player's words.</param>
/// <param name="WrittenAt">When.</param>
[ReadModel]
public record Thought(ThoughtId Id, PlayMeasure About, string Text, DateTimeOffset WrittenAt)
{
    public static Thought Reduce(ThoughtWrittenDown written, Thought? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), written.About, written.Text, written.WrittenAt);

    /// <summary>Every thought, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The thoughts, again after every change.</returns>
    public static ISubject<IEnumerable<Thought>> AllThoughts(IReadModels models) =>
        models.Observe<Thought>().Select(thoughts => (IEnumerable<Thought>)[.. thoughts.OrderByDescending(thought => thought.WrittenAt)]).AsLiveQuery();
}

/// <summary>Something the player chose to try.</summary>
/// <param name="Id">The try.</param>
/// <param name="About">The number it follows.</param>
/// <param name="Text">What it is, in the player's words.</param>
/// <param name="ChosenAt">When it began.</param>
/// <param name="EndedAt">When the player stopped, if they did.</param>
[ReadModel]
public record ChosenTry(TryId Id, PlayMeasure About, string Text, DateTimeOffset ChosenAt, DateTimeOffset? EndedAt)
{
    public static ChosenTry Reduce(SomethingToTryChosen chosen, ChosenTry? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), chosen.About, chosen.Text, chosen.ChosenAt, null);

    public static ChosenTry? Reduce(TryingEnded ended, ChosenTry? current) => current is null ? null : current with { EndedAt = ended.EndedAt };
}

/// <summary>One number on one side of a try.</summary>
/// <param name="Days">Days with play.</param>
/// <param name="Amount">How much there is to count from.</param>
/// <param name="Value">The number, or nothing when there is too little.</param>
public record TrySide(int Days, double Amount, double? Value);

/// <summary>A try with the number it follows, before and since. The two only follow each other in time.</summary>
/// <param name="Id">The try.</param>
/// <param name="Text">What it is.</param>
/// <param name="About">The number.</param>
/// <param name="Title">The number's name.</param>
/// <param name="CountedIn">What the amounts are.</param>
/// <param name="Needs">What each side needs before the number is shown.</param>
/// <param name="StartedAt">When it began.</param>
/// <param name="EndedAt">When it ended, if it did.</param>
/// <param name="Before">The last days with play before it.</param>
/// <param name="Since">Sessions started after it began and before it ended.</param>
[ReadModel]
public record TryProgress(
    Guid Id, string Text, PlayMeasure About, string Title, string CountedIn, string Needs, DateTimeOffset StartedAt, DateTimeOffset? EndedAt, TrySide Before, TrySide Since)
{
    /// <summary>Every try, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The tries, again after every change.</returns>
    public static ISubject<IEnumerable<TryProgress>> AllTries(IReadModels models) =>
        Timeline.Observe(models).CombineLatest(models.Observe<TimeMark>(), models.Observe<ChosenTry>(), Build).AsLiveQuery();

    internal static IEnumerable<TryProgress> Build(Visit[] visits, IEnumerable<TimeMark> marks, IEnumerable<ChosenTry> tries)
    {
        var sessions = PlayedSession.Build(visits, marks);
        return [.. tries.OrderByDescending(chosen => chosen.ChosenAt).Select(chosen => Follow(chosen, sessions))];
    }

    static TryProgress Follow(ChosenTry chosen, PlayedSession[] sessions)
    {
        var rule = MeasureRule.For(chosen.About);
        PlayedSession[] earlier = [.. sessions.Where(session => session.StartedAt < chosen.ChosenAt)];
        PlayedSession[] since = [.. sessions.Where(session => session.StartedAt >= chosen.ChosenAt && (chosen.EndedAt is null || session.StartedAt < chosen.EndedAt))];
        var usualTimes = PlayedSession.UsualMapTimes(earlier);
        return new(
            chosen.Id.Value, chosen.Text, chosen.About, rule.Title, rule.CountedIn, rule.NeedsForOneSide, chosen.ChosenAt, chosen.EndedAt,
            Side(PlayedSession.LatestDays(earlier, MeasureRule.RecentDays)), Side(since));

        TrySide Side(PlayedSession[] played)
        {
            var sample = rule.Read(played, usualTimes);
            var days = PlayedSession.DaysIn(played);
            return new(days, sample.Amount, days >= MeasureRule.LeastRecentDays && sample.Amount >= rule.LeastAmount ? sample.Value : null);
        }
    }
}
