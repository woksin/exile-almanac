using ExileAlmanac.Atlas.Waystones.Listing;

namespace ExileAlmanac.Atlas.Waystones.Adding;

/// <summary>Adds a rule of the player's own for waystones.</summary>
/// <param name="RuleId">The rule.</param>
/// <param name="Wish">Whether to avoid the line or to look for it.</param>
/// <param name="Text">Words from the line. Numbers in it are not compared.</param>
/// <param name="Min">The lowest number it is about, if any.</param>
/// <param name="Max">The highest number it is about, if any.</param>
/// <param name="Reason">Why, in the player's words, or empty.</param>
[Command]
public record AddWaystoneRule(WaystoneRuleId RuleId, WaystoneWish Wish, string Text, double? Min, double? Max, string Reason)
{
    public Result<WaystoneRuleAdded, ValidationResult> Handle(WaystoneRule? rule, TimeProvider clock) => rule is null
        ? new WaystoneRuleAdded(Wish, WaystoneLine.Read(Text).Pattern, Min, Max, Reason.Trim(), clock.GetUtcNow())
        : ValidationResult.Error("This rule is already on your list.", [nameof(RuleId)]);
}

public class AddWaystoneRuleValidator : CommandValidator<AddWaystoneRule>
{
    public AddWaystoneRuleValidator()
    {
        RuleFor(command => command.RuleId).NotNull().NotEqual(WaystoneRuleId.NotSet);
        RuleFor(command => command.Wish).IsInEnum();
        RuleFor(command => command.Text)
            .Cascade(FluentValidation.CascadeMode.Stop)
            .NotEmpty().WithMessage("Write some words from the modifier.")
            .MaximumLength(200).WithMessage("Use at most 200 characters for the modifier.")
            .Must(text => WaystoneLine.Read(text).Pattern.Any(char.IsLetter)).WithMessage("Write some words from the modifier, not only a number.");
        RuleFor(command => command.Max)
            .Must((command, max) => max is null || command.Min is null || max >= command.Min).WithMessage("The highest number must not be below the lowest.");
        RuleFor(command => command.Reason).NotNull().MaximumLength(300).WithMessage("Use at most 300 characters for the reason.");
    }
}

[EventType("waystone-rule-added")]
public record WaystoneRuleAdded(WaystoneWish Wish, string Text, double? Min, double? Max, string Reason, DateTimeOffset AddedAt);
