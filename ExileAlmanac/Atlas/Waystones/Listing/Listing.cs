using ExileAlmanac.Atlas.Waystones.Adding;
using ExileAlmanac.Atlas.Waystones.Removing;

namespace ExileAlmanac.Atlas.Waystones.Listing;

/// <summary>One of the player's own rules for waystones.</summary>
/// <param name="Id">The rule.</param>
/// <param name="Wish">Whether to avoid the line or to look for it.</param>
/// <param name="Text">Words from the line, with # for a number.</param>
/// <param name="Min">The lowest number it is about, if any.</param>
/// <param name="Max">The highest number it is about, if any.</param>
/// <param name="Reason">Why, in the player's words, or empty.</param>
/// <param name="AddedAt">When it was added.</param>
[ReadModel]
public record WaystoneRule(WaystoneRuleId Id, WaystoneWish Wish, string Text, double? Min, double? Max, string Reason, DateTimeOffset AddedAt)
{
    /// <summary>Every rule, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <returns>The rules, again after every change.</returns>
    public static ISubject<IEnumerable<WaystoneRule>> AllWaystoneRules(IReadModels models) =>
        models.Observe<WaystoneRule>().Select(rules => (IEnumerable<WaystoneRule>)[.. rules.OrderByDescending(rule => rule.AddedAt)]).AsLiveQuery();

    public static WaystoneRule Reduce(WaystoneRuleAdded added, WaystoneRule? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), added.Wish, added.Text, added.Min, added.Max, added.Reason, added.AddedAt);

    public static WaystoneRule? Reduce(WaystoneRuleRemoved removed, WaystoneRule? current) => null;

    /// <summary>Whether a line is what this rule is about. With a range, the first number in the line has to be in it.</summary>
    /// <param name="line">The line.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal bool Covers(WaystoneLine line) =>
        line.Pattern.Contains(Text, StringComparison.OrdinalIgnoreCase)
        && ((Min is null && Max is null) || (line.Value is { } value && value >= (Min ?? value) && value <= (Max ?? value)));
}
