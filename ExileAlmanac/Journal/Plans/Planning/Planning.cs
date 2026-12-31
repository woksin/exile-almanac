using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Plans.Listing;

namespace ExileAlmanac.Journal.Plans.Planning;

/// <summary>What a step asks for.</summary>
public enum PlanStepKind
{
    Unknown = 0,
    Maps = 1,
    Level = 2,
    Area = 3,
    Own = 4
}

/// <summary>One thing the player wants from a session.</summary>
/// <param name="Kind">What it asks for.</param>
/// <param name="Number">How many maps, or which level; 0 for other steps.</param>
/// <param name="StrategyId">The strategy the maps should belong to, or an empty identifier for any map.</param>
/// <param name="Text">The area's name, or the player's own words; empty for other steps.</param>
public record PlannedStep(PlanStepKind Kind, int Number, Guid StrategyId, string Text);

/// <summary>Says how long the player has and what they want to get done.</summary>
/// <param name="PlanId">The new plan.</param>
/// <param name="Minutes">How long they have.</param>
/// <param name="Steps">What they want, in their order.</param>
[Command]
public record PlanSession(PlanId PlanId, int Minutes, PlannedStep[] Steps)
{
    public Result<SessionPlanned, ValidationResult> Handle(SessionPlan? plan, TimeProvider clock) => plan is null
        ? new SessionPlanned(Minutes, [.. Steps.Select(step => step with { Text = step.Text.Trim() })], clock.GetUtcNow())
        : ValidationResult.Error("This session is already planned.", [nameof(PlanId)]);
}

public class PlanSessionValidator : CommandValidator<PlanSession>
{
    static readonly HashSet<string> _areaNames = [.. AreaCatalog.All.Select(area => area.Name)];

    public PlanSessionValidator()
    {
        RuleFor(command => command.PlanId).NotNull().NotEqual(PlanId.NotSet);
        RuleFor(command => command.Minutes).InclusiveBetween(10, SessionPlan.LongestHours * 60).WithMessage("Say how long you have: from 10 minutes to 12 hours.");
        RuleFor(command => command.Steps).NotEmpty().WithMessage("Add at least one thing you want to do.")
            .Must(steps => steps is null || steps.Length <= 12).WithMessage("Use at most 12 steps.")
            .Must(steps => steps is null || steps.Where(step => step.Kind == PlanStepKind.Maps).GroupBy(step => step.StrategyId).All(same => same.Count() == 1))
            .WithMessage("Put maps of the same kind in one step, so each map is counted once.");
        RuleForEach(command => command.Steps).ChildRules(step =>
        {
            step.RuleFor(value => value.Kind).Must(kind => kind is PlanStepKind.Maps or PlanStepKind.Level or PlanStepKind.Area or PlanStepKind.Own).WithMessage("Choose what this step is.");
            step.RuleFor(value => value.Number).InclusiveBetween(1, 200).When(value => value.Kind == PlanStepKind.Maps).WithMessage("The number of maps must be between 1 and 200.");
            step.RuleFor(value => value.Number).InclusiveBetween(2, 100).When(value => value.Kind == PlanStepKind.Level).WithMessage("The level must be between 2 and 100.");
            step.RuleFor(value => value.Text).NotNull().MaximumLength(120).WithMessage("Use at most 120 characters.");
            step.RuleFor(value => value.Text).Must(name => name is not null && _areaNames.Contains(name.Trim())).When(value => value.Kind == PlanStepKind.Area)
                .WithMessage("The almanac does not know this area. Choose one from the list, or write it as your own step.");
            step.RuleFor(value => value.Text).NotEmpty().When(value => value.Kind == PlanStepKind.Own).WithMessage("Write what you want to do.");
        });
    }
}

[EventType("session-planned")]
public record SessionPlanned(int Minutes, PlannedStep[] Steps, DateTimeOffset PlannedAt);

/// <summary>An area a step can name.</summary>
/// <param name="Id">Its name.</param>
[ReadModel]
public record PlannableArea(string Id)
{
    /// <summary>Every known area outside hideouts, by name.</summary>
    /// <returns>The areas.</returns>
    public static IEnumerable<PlannableArea> AllPlannableAreas() =>
        [.. AreaCatalog.All.Where(area => area.Kind != AreaKind.Hideout).Select(area => area.Name).Distinct().Order(StringComparer.Ordinal).Select(name => new PlannableArea(name))];
}
