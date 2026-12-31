using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Waystones.Listing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Atlas.Waystones.Checking;

/// <summary>
/// Holds copied waystones against the player's own rules. Nothing is recorded. It is a command and not a query because
/// several copied items are too long for an address.
/// </summary>
/// <param name="Text">One or more copied waystones.</param>
[Command]
public record CheckWaystones(string Text)
{
    /// <summary>The longest text accepted, enough for a few dozen waystones.</summary>
    public const int MaximumLength = 60_000;

    [Unprotected("Nothing is recorded, so no decision can rest on a stale rule. The screen checks again when the rules change.")]
    public async Task<WaystoneCheck> Handle(IReadModels models) => WaystoneCheck.Of(Text, await models.GetInstances<WaystoneRule>());
}

public class CheckWaystonesValidator : CommandValidator<CheckWaystones>
{
    public CheckWaystonesValidator() =>
        RuleFor(command => command.Text)
            .NotEmpty().WithMessage("Paste a waystone first.")
            .MaximumLength(CheckWaystones.MaximumLength).WithMessage("That is too much at once. Paste fewer waystones.");
}

/// <summary>What the player's rules say about some waystones.</summary>
/// <param name="Stones">The waystones, the one that fits the rules best first.</param>
/// <param name="OtherItems">How many items in the text were not waystones.</param>
public record WaystoneCheck(CheckedWaystone[] Stones, int OtherItems)
{
    /// <summary>
    /// Checks and ranks waystones: fewest rules to avoid first, then most rules to look for. Every rule weighs the same.
    /// One that is not identified comes last, since its modifiers cannot be read.
    /// </summary>
    /// <param name="text">The copied text.</param>
    /// <param name="rules">The player's rules.</param>
    /// <returns>The waystones in order.</returns>
    internal static WaystoneCheck Of(string text, IEnumerable<WaystoneRule> rules)
    {
        WaystoneRule[] all = [.. rules];

        // An item pasted straight after another can start in the middle of a line.
        var items = ItemText.ParseAll(text.Replace("Item Class:", "\nItem Class:", StringComparison.Ordinal));
        CheckedWaystone[] stones = [.. items.Select(Waystone.From).OfType<Waystone>().Select(stone => CheckedWaystone.Of(stone, all))];
        return new([.. stones.Select(stone => stone with { Rank = 1 + stones.Count(other => other.IsBetterThan(stone)) }).OrderBy(stone => stone.Rank)], items.Length - stones.Length);
    }
}

/// <summary>A waystone and what the player's rules say about it.</summary>
/// <param name="Name">The name.</param>
/// <param name="Rarity">The rarity.</param>
/// <param name="Tier">The tier, or 0 when the text does not say.</param>
/// <param name="Corrupted">Whether it is corrupted.</param>
/// <param name="Unidentified">Whether its modifiers are still hidden.</param>
/// <param name="Rank">Its place among those checked; equals share a place.</param>
/// <param name="ToAvoid">How many rules say avoid.</param>
/// <param name="ToLookFor">How many rules say look for.</param>
/// <param name="Properties">The lines with a label.</param>
/// <param name="Modifiers">The modifiers.</param>
public record CheckedWaystone(
    string Name, string Rarity, int Tier, bool Corrupted, bool Unidentified, int Rank, int ToAvoid, int ToLookFor, CheckedLine[] Properties, CheckedLine[] Modifiers)
{
    internal static CheckedWaystone Of(Waystone stone, WaystoneRule[] rules)
    {
        CheckedLine[] Check(WaystoneLine[] lines) => [.. lines.Select(line => new CheckedLine(
            line.Text, line.Pattern, [.. rules.Where(rule => rule.Covers(line)).Select(rule => new RuleHit(rule.Id.Value, rule.Wish, rule.Text, rule.Reason))]))];

        var properties = Check(stone.Properties);
        var modifiers = Check(stone.Modifiers);

        // A rule that fits two lines is still one rule.
        var hits = properties.Concat(modifiers).SelectMany(line => line.Hits).DistinctBy(hit => hit.RuleId).ToLookup(hit => hit.Wish);
        return new(stone.Name, stone.Rarity, stone.Tier, stone.Corrupted, stone.Unidentified, 1, hits[WaystoneWish.Avoid].Count(), hits[WaystoneWish.LookFor].Count(), properties, modifiers);
    }

    internal bool IsBetterThan(CheckedWaystone other) =>
        (Unidentified, ToAvoid, -ToLookFor).CompareTo((other.Unidentified, other.ToAvoid, -other.ToLookFor)) < 0;
}

/// <summary>A line of a waystone and the rules about it.</summary>
/// <param name="Text">The line.</param>
/// <param name="Pattern">The line with # for every number, to make a rule from.</param>
/// <param name="Hits">The player's rules about it.</param>
public record CheckedLine(string Text, string Pattern, RuleHit[] Hits);

/// <summary>A rule of the player's that is about a line.</summary>
/// <param name="RuleId">The rule.</param>
/// <param name="Wish">Whether it says avoid or look for.</param>
/// <param name="Rule">The words it goes by.</param>
/// <param name="Reason">Why, in the player's words, or empty.</param>
public record RuleHit(Guid RuleId, WaystoneWish Wish, string Rule, string Reason);
