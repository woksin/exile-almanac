namespace ExileAlmanac.Journal.Sessions.PassiveClicks;

/// <summary>A click on the passive tree, as the log words it. It is a plan until the player confirms it, which the log never says.</summary>
/// <param name="TakenBack">Whether the passive was given back rather than picked.</param>
/// <param name="At">When.</param>
/// <param name="PassiveId">The text id of the passive in the game's data.</param>
/// <param name="Name">Its name, in the language of the game client.</param>
public record PassiveClick(bool TakenBack, DateTimeOffset At, string PassiveId, string Name);

/// <summary>The clicks on the passive tree in one play session, oldest first.</summary>
/// <param name="Id">The session.</param>
/// <param name="Clicks">The clicks.</param>
[ReadModel]
public record SessionPassiveClicks(PlaySessionId Id, PassiveClick[] Clicks)
{
    public static SessionPassiveClicks Reduce(PassivePicked picked, SessionPassiveClicks? current, EventContext context) =>
        With(current, context, new(false, picked.PickedAt, picked.PassiveId, picked.Name));

    public static SessionPassiveClicks Reduce(PassiveTakenBack taken, SessionPassiveClicks? current, EventContext context) =>
        With(current, context, new(true, taken.TakenBackAt, taken.PassiveId, taken.Name));

    /// <summary>
    /// Leaves out the clicks that are already recorded. Equal clicks are counted: a passive can be picked, given back and
    /// picked again within the one second the log can tell apart.
    /// </summary>
    /// <param name="clicks">All clicks the log has for the session.</param>
    /// <param name="recorded">What is recorded, if anything.</param>
    /// <returns>The new ones, in the log's order.</returns>
    public static PassiveClick[] NewOf(IEnumerable<PassiveClick> clicks, SessionPassiveClicks? recorded)
    {
        var known = (recorded?.Clicks ?? []).CountBy(click => click).ToDictionary();
        return [.. clicks.Where(click =>
        {
            var left = known.GetValueOrDefault(click);
            known[click] = left - 1;
            return left <= 0;
        })];
    }

    static SessionPassiveClicks With(SessionPassiveClicks? current, EventContext context, PassiveClick click)
    {
        var earlier = current?.Clicks ?? [];
        var at = earlier.Length;
        while (at > 0 && earlier[at - 1].At > click.At)
            at--;
        return new(Guid.Parse(context.EventSourceId.Value), [.. earlier[..at], click, .. earlier[at..]]);
    }
}

/// <summary>The player picked a passive on the tree. The log does not say whether the choice was confirmed.</summary>
[EventType("passive-picked")]
public record PassivePicked(string PassiveId, string Name, DateTimeOffset PickedAt);

/// <summary>The player took a passive back. The log does not say whether the choice was confirmed.</summary>
[EventType("passive-taken-back")]
public record PassiveTakenBack(string PassiveId, string Name, DateTimeOffset TakenBackAt);
